"""根据自有 PNG 素材写出 PetNest 外观清单，不修改或复制图像。"""
import argparse
import json
from pathlib import Path
import re
import struct

CUES = {
    "idle": "待机", "look": "好奇", "walk": "散步", "drag": "拖动", "pat": "摸头",
    "talk": "说话", "work": "工作", "log": "记事", "code": "编程", "study": "学习",
    "music": "音乐", "focus": "专注", "eat": "进食", "sleep": "睡眠", "play": "游戏",
    "travel": "旅行", "welcome": "欢迎", "reward": "庆祝",
}


def size_of(file):
    if file.is_symlink() or not file.is_file() or file.stat().st_size > 4 * 1024**2:
        raise ValueError(f"{file.name} 不是普通图片，或超过 4 MiB")
    with file.open("rb") as src:
        head = src.read(26)
    if len(head) < 26 or not head.startswith(b"\x89PNG\r\n\x1a\n") or head[12:16] != b"IHDR":
        raise ValueError(f"{file.name} 不是 PNG")
    w, h = struct.unpack(">II", head[16:24])
    if w != h or not 16 <= w <= 2048:
        raise ValueError(f"{file.name} 不是 16–2048 像素的正方形")
    return w


def manifest(root, key, name, version, licence, duration):
    if not re.fullmatch(r"[a-z][a-z0-9_-]{0,31}(\.[a-z][a-z0-9_-]{0,31}){0,3}", key):
        raise ValueError("ID 请用小写字母开头，例：studio.tide")
    if not re.fullmatch(r"[0-9]{1,4}\.[0-9]{1,4}\.[0-9]{1,4}", version):
        raise ValueError("版本示例：1.0.0")
    if not 20 <= duration <= 10000:
        raise ValueError("帧间隔须为 20–10000 毫秒")
    if not 0 < len(name.encode("utf-16-le")) <= 36 or not 0 < len(licence.encode("utf-16-le")) <= 400:
        raise ValueError("名称 1–18 字，授权说明 1–200 字")
    clips, bindings = [], []
    edge, total, count = 0, 0, 0
    for cue, label in CUES.items():
        folder = root / cue
        if not folder.is_dir():
            continue
        if folder.is_symlink() or not folder.resolve().is_relative_to(root):
            raise ValueError(f"不读取链接目录：{cue}")
        series = {}
        for file in folder.iterdir():
            if file.suffix.lower() != ".png":
                continue
            match = re.fullmatch(r"(?:frame_)?([0-9]{1,5})(?:_([0-9]{1,5}))?\.png", file.name, re.I)
            if not match:
                raise ValueError(f"{cue}/{file.name}：文件名需要 000.png 或 frame_000_83.png")
            index = int(match[1])
            ms = int(match[2]) if match[2] else duration
            if index in series or not 20 <= ms <= 10000:
                raise ValueError(f"{cue}/{file.name}：帧号重复或时长不合法")
            width = size_of(file)
            if edge and edge != width:
                raise ValueError(f"{cue}/{file.name}：画布尺寸与其他帧不同")
            edge = width
            total += file.stat().st_size
            count += 1
            if total > 96 * 1024**2 or count > 2048 or len(series) >= 500:
                raise ValueError(f"超过本版素材预算：{cue}")
            series[index] = {"index": index, "path": file.relative_to(root).as_posix(), "ms": ms}
        if not series or sorted(series) != list(range(len(series))):
            raise ValueError(f"{cue}：请从 0 开始连续编号")
        frames = [series[i] for i in range(len(series))]
        clips.append({"id": cue, "name": label, "kind": "static" if len(series) == 1 else "sequence",
                      "loop": cue not in ("reward", "pat", "welcome"), "frames": frames})
        bindings.append({"cue": cue, "body": cue})
    if not clips or clips[0]["id"] != "idle":
        raise ValueError("缺少 idle/000.png 待机图")
    return {"schemaVersion": 1, "id": key, "version": version, "name": name, "renderer": "png",
            "canvas": [edge, edge], "anchor": [0.5, 0.94], "license": licence,
            "clips": clips, "bindings": bindings}


def main():
    options = argparse.ArgumentParser(description=__doc__)
    options.add_argument("folder", type=Path)
    options.add_argument("--id", required=True)
    options.add_argument("--name", required=True)
    options.add_argument("--version", default="1.0.0")
    options.add_argument("--license", required=True)
    options.add_argument("--ms", type=int, default=100)
    args = options.parse_args()
    try:
        root = args.folder.resolve(strict=True)
        obj = manifest(root, args.id, args.name.strip(), args.version, args.license.strip(), args.ms)
        path = root / f"appearance-{args.version}.json"
        with path.open("x", encoding="utf-8", newline="\n") as out:
            json.dump(obj, out, ensure_ascii=False, indent=2)
            out.write("\n")
        print(f"已写入 {path}，共 {len(obj['clips'])} 段。请在外观页面校验透明度、解码与绑定。")
    except FileExistsError:
        options.error("同版清单已存在，请提升 --version 或另存素材副本。")
    except (OSError, ValueError) as err:
        options.error(str(err))


if __name__ == "__main__":
    main()
