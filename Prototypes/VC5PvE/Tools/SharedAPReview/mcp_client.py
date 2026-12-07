"""Small local MCP client. Reuses the existing Unity MCP server; no dependencies."""
import json, sys, urllib.request
BASE = 'http://127.0.0.1:8080/mcp'
headers = {'Content-Type':'application/json','Accept':'application/json, text/event-stream'}
sequence = 0
def rpc(method, params=None, notification=False):
    global sequence
    sequence += 1
    body = {'jsonrpc':'2.0','method':method,'params':params or {}}
    if not notification: body['id'] = sequence
    request = urllib.request.Request(BASE, json.dumps(body).encode('utf-8'), headers)
    with urllib.request.urlopen(request, timeout=90) as response:
        session = response.headers.get('Mcp-Session-Id')
        if session: headers['Mcp-Session-Id'] = session
        raw = response.read().decode('utf-8')
    if not raw.strip(): return None
    if raw.startswith('event:') or raw.startswith('data:'):
        messages = [json.loads(line[5:].strip()) for line in raw.splitlines() if line.startswith('data:')]
        return next((m for m in reversed(messages) if 'result' in m or 'error' in m), messages[-1])
    return json.loads(raw)
rpc('initialize', {'protocolVersion':'2024-11-05','capabilities':{},'clientInfo':{'name':'vc5-local-review','version':'1.0'}})
rpc('notifications/initialized', notification=True)
args = json.load(sys.stdin)
instance = args.pop('_instance', None)
if instance:
    pin=rpc('tools/call', {'name':'set_active_instance','arguments':{'instance':instance}})
    if 'error' in pin: raise RuntimeError(pin)
result=rpc(sys.argv[1], args)
payload = result.get('result', result)
if isinstance(payload, dict) and 'structuredContent' in payload:
    payload = payload['structuredContent']
    if isinstance(payload, dict) and set(payload) == {'result'}: payload = payload['result']
elif isinstance(payload, dict) and payload.get('content'):
    blocks = payload['content']
    if len(blocks) == 1 and blocks[0].get('type') == 'text':
        try: payload = json.loads(blocks[0]['text'])
        except ValueError: payload = blocks[0]['text']
print(json.dumps(payload, ensure_ascii=False))
