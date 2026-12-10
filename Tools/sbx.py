"""Petit client sbox-cli : sbx.call(tool, args) -> resultat (dict/list ou texte)."""
import json, subprocess, sys

CLI = r"B:\SteamLibrary\steamapps\common\sbox\bin\managed\sbox-cli.exe"
PROJECT = r"B:\repos\constructs2"


def call(tool, args=None, timeout=600):
    cmd = [CLI, "--call", tool]
    if args is not None:
        cmd.append(json.dumps(args))
    r = subprocess.run(cmd, cwd=PROJECT, capture_output=True, text=True, encoding="utf-8", timeout=timeout)
    out = r.stdout.strip()
    if r.returncode != 0:
        raise RuntimeError(f"{tool}: {r.stderr.strip() or out}")
    try:
        return json.loads(out)
    except Exception:
        return out


def schema(tool):
    res = call("search_tools", {"query": tool})
    for t in res["tools"]:
        if t["name"] == tool:
            return t["inputSchema"]


if __name__ == "__main__":
    tool = sys.argv[1]
    if tool == "schema":
        print(json.dumps(schema(sys.argv[2]), indent=1, ensure_ascii=False))
    else:
        args = json.loads(sys.argv[2]) if len(sys.argv) > 2 else None
        res = call(tool, args)
        print(json.dumps(res, indent=1, ensure_ascii=False) if not isinstance(res, str) else res)
