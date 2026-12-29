"""PetNest 本地合成工作进程：每条请求一行，只向父进程返回 PCM WAV 和计时。"""
import base64
import contextlib
import gc
import io
import json
import os
from pathlib import Path
import faulthandler
import subprocess
import sys
import threading
import time
from unittest.mock import patch

ROOT = Path(sys.argv[1]).resolve()
STYLE = sys.argv[2]
IDLE = 300
OUT = os.fdopen(os.dup(sys.stdout.fileno()), "wb", buffering=0)
os.dup2(sys.stderr.fileno(), sys.stdout.fileno())
os.environ.update(HF_HUB_OFFLINE="1", TRANSFORMERS_OFFLINE="1", MODELSCOPE_OFFLINE="1",
                  USE_TF="0", USE_FLAX="0", OMP_NUM_THREADS="4", TOKENIZERS_PARALLELISM="false", PYTHONDONTWRITEBYTECODE="1")
sys.path.insert(0, str(ROOT / "CosyVoice"))
sys.path.append(str(ROOT / "CosyVoice/third_party/Matcha-TTS"))

def reply(**fields):
    OUT.write((json.dumps(fields, separators=(",", ":")) + "\n").encode("ascii"))

def hidden_windows():
    if sys.platform != "win32":
        return
    parent = subprocess.Popen
    class Child(parent):
        def __init__(self, *args, **kwargs):
            if len(args) <= 13:
                kwargs["creationflags"] = (kwargs.get("creationflags", 0) & ~subprocess.CREATE_NEW_CONSOLE) | subprocess.CREATE_NO_WINDOW
            super().__init__(*args, **kwargs)
    subprocess.Popen = Child

def load():
    import torch
    import soundfile
    import torchaudio
    from cosyvoice.cli.cosyvoice import AutoModel
    from cosyvoice.cli.model import CosyVoice3Model
    torch.set_num_threads(4)
    def read_audio(name, **kwargs):
        samples, rate = soundfile.read(name, dtype="float32", always_2d=True)
        return torch.from_numpy(samples.T), rate
    torchaudio.load = read_audio
    folder = ROOT / "models/FeiyuVoice-CosyVoice3"
    data = json.loads((folder / "manifest.json").read_text(encoding="utf-8-sig"))
    style = data["styles"][STYLE]
    original = CosyVoice3Model.load
    def weights(self, llm_model, flow_model, hift_model):
        return original(self, str(folder / style["llm_checkpoint"]), flow_model, hift_model)
    with patch.object(CosyVoice3Model, "load", weights):
        model = AutoModel(model_dir=str(folder / data["base_model_dir"]), fp16=torch.cuda.is_available(), load_trt=False, load_vllm=False)
    ref = str(folder / style["reference_audio"])
    params = data["inference"]
    prompt = params["prompt_prefix"] + style["reference_text"]
    model.add_zero_shot_spk(model.frontend.text_normalize(prompt, split=False, text_frontend=True), ref, "local")
    if "local" in model.frontend.spk2info:
        model.frontend.speech_tokenizer_session = None
        model.frontend.campplus_session = None
        gc.collect()
        if torch.cuda.is_available():
            torch.cuda.empty_cache()
    return model, prompt, ref, params

def synthesize(state, text, speed):
    import numpy as np
    import soundfile
    import torch
    from cosyvoice.utils.common import set_all_random_seed
    model, prompt, ref, params = state
    set_all_random_seed(params.get("seed", 42))
    with torch.inference_mode():
        parts = [part["tts_speech"].detach().cpu().numpy()[0] for part in model.inference_zero_shot(
            text, prompt, ref, zero_shot_spk_id="local", speed=speed, stream=False, text_frontend=True)]
    sound = np.concatenate(parts)
    if len(sound) > model.sample_rate * 90:
        raise ValueError("duration")
    buf = io.BytesIO()
    soundfile.write(buf, sound, model.sample_rate, format="WAV", subtype="PCM_16")
    return base64.b64encode(buf.getvalue()).decode("ascii")

def run():
    hidden_windows()
    if os.environ.get("PETNEST_VOICE_TEST") == "1":
        faulthandler.dump_traceback_later(210, exit=True)
    state = None
    while True:
        watchdog = threading.Timer(IDLE, os._exit, (0,))
        watchdog.daemon = True
        watchdog.start()
        line = sys.stdin.buffer.readline()
        watchdog.cancel()
        if not line:
            return
        try:
            request = json.loads(line)
            text = request["text"]
            if len(text) > 240 or STYLE not in ("cute","gentle"):
                raise ValueError("parameters")
            start = time.monotonic()
            if state is None:
                state = load()
            start_voice = time.monotonic()
            audio = synthesize(state, text, max(.75, min(1.35, float(request["speed"])))) if text else ""
            reply(ok=True, pid=os.getpid(), load=round(start_voice-start,3), elapsed=round(time.monotonic()-start_voice,3), wav=audio)
        except Exception as err:
            reply(ok=False, error=type(err).__name__)
            return

if __name__ == "__main__":
    with contextlib.redirect_stdout(sys.stderr):
        run()
