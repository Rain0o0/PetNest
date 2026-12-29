"""为手写的单份 JSON 内容清单生成兼容 API 1 的 packageHash，不覆盖原文件。"""
import hashlib
import json
from pathlib import Path
import sys

def pack(path: Path, output: Path):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    keys = ["id", "version", "apiRange", "capabilities", "entry", "license", "publisher", "name"]
    if not set(keys + ["items"]) <= set(data) or set(data) - set(keys + ["items", "packageHash"]):
        raise ValueError("清单字段不匹配")
    perms = {"calendar": "focus.summary", "station": "town.broadcast", "flashcards": "cards.show"}
    if (data["apiRange"] != 1 or data["entry"] not in perms
            or data["capabilities"] != [perms[data["entry"]]]):
        raise ValueError("入口与权限不匹配")
    cards = data["items"]
    if not isinstance(cards, list) or not 1 <= len(cards) <= 12:
        raise ValueError("每包 1 至 12 条")
    if data["entry"] == "flashcards":
        for row in cards:
            if row.count("|") != 1:
                raise ValueError("问答卡请用 问题|答案")
            front, back = row.split("|")
            if not front.strip() or not back.strip() or len(front) > 100 or len(back) > 140:
                raise ValueError("问答卡为空或过长")
    fields = [",".join(data[k]) if k == "capabilities" else str(data[k]) for k in keys] + cards
    if any(not x.strip() or not x.isprintable() or len(x)>160 for x in fields):
        raise ValueError("请使用单行短文本")
    data["packageHash"] = hashlib.sha256("\n".join(fields).encode()).hexdigest().upper()
    text = json.dumps(data, ensure_ascii=False, indent=2)+"\n"
    if len(text) > 8192 or output.suffix.lower() != ".json":
        raise ValueError("输出需要是不超过 8192 字符的 JSON")
    with output.open("x", encoding="utf-8", newline="\n") as handle:
        handle.write(text)
    print(data["id"], data["version"], data["packageHash"])

if __name__ == "__main__":
    if len(sys.argv)!=3:
        raise SystemExit("用法：python pack_addon.py 输入.json 新文件.json")
    pack(Path(sys.argv[1]),Path(sys.argv[2]))
