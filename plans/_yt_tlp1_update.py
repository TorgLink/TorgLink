"""TLP-1: comment + refresh attachments via YouTrack REST. Token from local mcp.json, never printed."""
import json, subprocess, sys, urllib.request, uuid
from pathlib import Path

MCP = Path(r"C:\Users\Igor\.cursor\mcp.json")
BASE = "https://botticelli.youtrack.cloud/api"
ISSUE = "TLP-1"
ROOT = Path(r"D:\Work\TorgLink")

def token() -> str:
    data = json.loads(MCP.read_text(encoding="utf-8"))
    try:
        h = data["mcpServers"]["youtrack"]["env"]["AUTH_HEADER"]
    except KeyError:
        sys.exit("AUTH_HEADER not found in mcp.json youtrack env")
    t = h.split(None, 1)[1] if h.lower().startswith("bearer ") else h
    return t.strip()

TOK = token()
HDR = {"Authorization": f"Bearer {TOK}", "Accept": "application/json"}

def api_get(path):
    req = urllib.request.Request(BASE + path, headers=HDR)
    return json.loads(urllib.request.urlopen(req).read().decode("utf-8"))

def api_post(path, payload):
    body = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(BASE + path, data=body, headers={**HDR, "Content-Type": "application/json"}, method="POST")
    return urllib.request.urlopen(req)

def upload(path: Path):
    boundary = uuid.uuid4().hex
    name = path.name
    data = path.read_bytes()
    pre = f"--{boundary}\r\nContent-Disposition: form-data; name=\"file\"; filename=\"{name}\"\r\nContent-Type: application/octet-stream\r\n\r\n".encode()
    post = f"\r\n--{boundary}--\r\n".encode()
    url = f"{BASE}/issues/{ISSUE}/attachments?fields=id,name"
    cmd = ["curl.exe", "-sS", "-X", "POST", url, "-H", f"Authorization: Bearer {TOK}", "-F", f"file=@{path}"]
    out = subprocess.run(cmd, capture_output=True, text=True, encoding="utf-8", errors="replace")
    if out.returncode != 0:
        sys.exit(f"curl failed for {name}: {out.stderr}")
    return out.stdout

COMMENT = """Опрос §16 закрыт. Ключевые решения (план §2 №26–53, ODT/PNG пересобраны):

- CR timeout 24ч; Leave = TECH LeaveNotice (не CR); Banned видит Owner/Admin + 1:1; Pending не видит состав; цель ~50 NetworkId
- Sender keys в v1 (не GCK); снапшот = полный дамп + подписи каждого голосовавшего; кворум N = NetworkId с ≥1 принятым пингом за 24ч
- Rate limit ≤10 put/мин/NetworkId → 429; CR раньше MSG >10 KiB; RejectMember нет; окно правки без лимита в v1
- Один SetAttachmentPolicy; fan-out = один put + multi-target; Mesh только unicast; CR receipt = один (первый узел или любой сервер)
- При ручном Mesh сервер в приоритете и для ленты; UI доставки — общий статус; SHO-31 обязателен до кода групп
- Blob ленты Ephemeral ≤1 сутки; авто re-share sender key после Exclude/Ban/Leave; 1:1 TTL 30 дней; стирать ленту/keyring у исключённого
- RetentionClass State=0 / Ephemeral=1, default State; после ChangeOwner → Member; Leave Role для истории, rejoin → Member; боты не Owner/Admin
- Причина бана обязательна 1–15; комментарий ≤30 символов везде

Вложения плана/ODT/PNG обновлены."""

def main():
    issue = api_get(f"/issues/{ISSUE}?fields=id,attachments(id,name)")
    print("issue:", issue["id"])
    r = api_post(f"/issues/{ISSUE}/comments?fields=id", {"text": COMMENT})
    print("comment:", r.status)
    names = ["TLP-1-groups-architecture.md", "group-support-schema.odt", "group-support-schema.png"]
    existing = {a["name"]: a["id"] for a in issue.get("attachments", [])}
    for n in names:
        p = ROOT / "plans" / n
        if n in existing:
            req = urllib.request.Request(f"{BASE}/issues/{ISSUE}/attachments/{existing[n]}", headers=HDR, method="DELETE")
            urllib.request.urlopen(req)
            print("deleted old:", n)
        print("uploaded:", upload(p)[:120])

if __name__ == "__main__":
    main()
