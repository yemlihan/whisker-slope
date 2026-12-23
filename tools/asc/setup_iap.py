"""Creates/updates the in-app purchases in App Store Connect via the API. Reads credentials from env only; never prints them."""
import os, sys, json, time
import jwt, requests

def _warn(m): print("::warning::" + m)
_miss = [k for k in ("ASC_KEY_ID", "ASC_ISSUER_ID", "ASC_KEY_CONTENT") if not os.environ.get(k)]
if _miss:
    _warn("missing/empty secrets: " + ",".join(_miss)); sys.exit(1)
KEY_ID = os.environ["ASC_KEY_ID"]; ISSUER = os.environ["ASC_ISSUER_ID"]; KEY = os.environ["ASC_KEY_CONTENT"]
if "BEGIN" not in KEY:
    import base64
    try: KEY = base64.b64decode(KEY).decode()
    except Exception: pass
import re
KEY_ID = KEY_ID.strip(); ISSUER = ISSUER.strip().strip('"')
_b = KEY.strip().strip('"')
_body = re.sub(r"-----[A-Z ]+-----|\s", "", _b.replace("\\n", ""))
KEY = "-----BEGIN PRIVATE KEY-----\n" + "\n".join(_body[i:i+64] for i in range(0, len(_body), 64)) + "\n-----END PRIVATE KEY-----\n"
print("::notice::diag keyid_len=%d issuer_len=%d issuer_dashes=%d key_b64_len=%d" % (len(KEY_ID), len(ISSUER), ISSUER.count("-"), len(_body)))
BASE = "https://api.appstoreconnect.apple.com"
cfg = json.load(open(os.path.join(os.path.dirname(__file__), "products.json")))

def token():
    return jwt.encode({"iss": ISSUER, "exp": int(time.time()) + 1100, "aud": "appstoreconnect-v1"}, KEY,
                      algorithm="ES256", headers={"kid": KEY_ID, "typ": "JWT"})

def api(method, path, body=None, params=None):
    r = requests.request(method, BASE + path if path.startswith("/") else path,
                         headers={"Authorization": "Bearer " + token(), "Content-Type": "application/json"},
                         json=body, params=params, timeout=60)
    return r

_log=[]
def note(msg): _log.append(msg)
_errs=[]
def err(msg): _errs.append(msg)

def fail_text(r):
    try: return "; ".join(e.get("detail", e.get("title", "")) for e in r.json().get("errors", []))[:300]
    except Exception: return r.text[:200]

try:
    r = api("GET", "/v1/apps", params={"filter[bundleId]": cfg["bundleId"]})
except Exception as e:
    _warn("api call crashed: %s: %s" % (type(e).__name__, str(e)[:150])); sys.exit(1)
if r.status_code != 200 or not r.json().get("data"):
    err("app lookup failed %s %s" % (r.status_code, fail_text(r))); sys.exit(1)
app_id = r.json()["data"][0]["id"]
note("app found")

existing = {}
r = api("GET", "/v1/apps/%s/inAppPurchasesV2" % app_id, params={"limit": 200})
if r.status_code == 200:
    for d in r.json()["data"]: existing[d["attributes"]["productId"]] = d["id"]
else:
    err("list iaps failed %s %s" % (r.status_code, fail_text(r)))

# territories
terrs = []
url = "/v1/territories?limit=200"
while url:
    r = api("GET", url)
    if r.status_code != 200: break
    j = r.json(); terrs += [t["id"] for t in j["data"]]
    url = j.get("links", {}).get("next")

for p in cfg["products"]:
    pid = p["id"]
    iap = existing.get(pid)
    if not iap:
        body = {"data": {"type": "inAppPurchases", "attributes": {
            "name": p["en"][0], "productId": pid, "inAppPurchaseType": p["type"],
            "reviewNote": "Digital currency / unlock for the game. Use the Shop tab.", "familySharable": False},
            "relationships": {"app": {"data": {"type": "apps", "id": app_id}}}}}
        r = api("POST", "/v2/inAppPurchases", body)
        if r.status_code not in (200, 201):
            err("%s create failed %s %s" % (pid, r.status_code, fail_text(r))); continue
        iap = r.json()["data"]["id"]; note("%s created" % pid)
    else:
        note("%s exists" % pid)

    for loc, key in (("en-US", "en"), ("tr", "tr")):
        body = {"data": {"type": "inAppPurchaseLocalizations", "attributes": {
            "locale": loc, "name": p[key][0], "description": p[key][1]},
            "relationships": {"inAppPurchaseV2": {"data": {"type": "inAppPurchases", "id": iap}}}}}
        r = api("POST", "/v1/inAppPurchaseLocalizations", body)
        if r.status_code not in (200, 201) and "already" not in fail_text(r).lower() and r.status_code != 409:
            err("%s loc %s failed %s %s" % (pid, loc, r.status_code, fail_text(r)))

    if terrs:
        body = {"data": {"type": "inAppPurchaseAvailabilities", "attributes": {"availableInNewTerritories": True},
                "relationships": {"inAppPurchase": {"data": {"type": "inAppPurchases", "id": iap}},
                                  "availableTerritories": {"data": [{"type": "territories", "id": t} for t in terrs]}}}}
        r = api("POST", "/v1/inAppPurchaseAvailabilities", body)
        if r.status_code not in (200, 201) and r.status_code != 409:
            err("%s availability failed %s %s" % (pid, r.status_code, fail_text(r)))

    # price (USA base territory)
    point = None
    url = "/v2/inAppPurchases/%s/pricePoints" % iap
    params = {"filter[territory]": "USA", "limit": 200}
    while url and not point:
        r = api("GET", url, params=params); params = None
        if r.status_code != 200: err("%s pricepoints failed %s %s" % (pid, r.status_code, fail_text(r))); break
        j = r.json()
        for d in j["data"]:
            if abs(float(d["attributes"]["customerPrice"]) - float(p["usd"])) < 0.001: point = d["id"]; break
        url = j.get("links", {}).get("next")
    if point:
        body = {"data": {"type": "inAppPurchasePriceSchedules",
                "relationships": {"inAppPurchase": {"data": {"type": "inAppPurchases", "id": iap}},
                                  "baseTerritory": {"data": {"type": "territories", "id": "USA"}},
                                  "manualPrices": {"data": [{"type": "inAppPurchasePrices", "id": "${p1}"}]}}},
                "included": [{"type": "inAppPurchasePrices", "id": "${p1}", "attributes": {"startDate": None},
                              "relationships": {"inAppPurchasePricePoint": {"data": {"type": "inAppPurchasePricePoints", "id": point}}}}]}
        r = api("POST", "/v1/inAppPurchasePriceSchedules", body)
        if r.status_code in (200, 201): note("%s price $%s set" % (pid, p["usd"]))
        else: err("%s price failed %s %s" % (pid, r.status_code, fail_text(r)))
    else:
        err("%s no USD price point %s" % (pid, p["usd"]))

# final states
r = api("GET", "/v1/apps/%s/inAppPurchasesV2" % app_id, params={"limit": 200})
if r.status_code == 200:
    for d in r.json()["data"]:
        note("STATE %s = %s" % (d["attributes"]["productId"], d["attributes"]["state"]))

print("::notice::" + " | ".join(m for m in _log if m.startswith("STATE")))
print("::warning::" + (" | ".join(_errs) or "no errors")[:1500])
