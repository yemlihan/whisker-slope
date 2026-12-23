import os, re, time, hashlib
import jwt, requests
KEY_ID=os.environ["ASC_KEY_ID"].strip(); ISSUER=os.environ["ASC_ISSUER_ID"].strip().strip('"')
body=re.sub(r"-----[A-Z ]+-----|\s","",os.environ["ASC_KEY_CONTENT"].strip().strip('"').replace("\\n",""))
KEY="-----BEGIN PRIVATE KEY-----\n"+"\n".join(body[i:i+64] for i in range(0,len(body),64))+"\n-----END PRIVATE KEY-----\n"
B="https://api.appstoreconnect.apple.com"
def api(m,p,j=None,params=None):
    t=jwt.encode({"iss":ISSUER,"exp":int(time.time())+1100,"aud":"appstoreconnect-v1"},KEY,algorithm="ES256",headers={"kid":KEY_ID,"typ":"JWT"})
    return requests.request(m,B+p,headers={"Authorization":"Bearer "+t,"Content-Type":"application/json"},json=j,params=params,timeout=120)
out=[]
app=api("GET","/v1/apps",params={"filter[bundleId]":"com.yemlihan.whiskerslope"}).json()["data"][0]["id"]
iaps={x["attributes"]["productId"]:x["id"] for x in api("GET","/v1/apps/%s/inAppPurchasesV2"%app,params={"limit":200}).json().get("data",[])}
d=os.path.join(os.path.dirname(__file__),"review")
NOTE={"ws_remove_ads":"Open the app, tap SHOP in the bottom bar, then the OFFERS tab. The Remove Ads card is there.","ws_starter_pack":"Open the app, tap SHOP in the bottom bar, then the OFFERS tab. The Starter Pack card is there.","ws_coins_small":"Open the app, tap SHOP in the bottom bar, then the COINS tab.","ws_coins_large":"Open the app, tap SHOP in the bottom bar, then the COINS tab."}
for pid,iid in sorted(iaps.items()):
    n=NOTE.get(pid,"Open the app, tap SHOP in the bottom bar, then the GEMS tab. The product is a card with a price button. The screenshot is an illustration of the shop screen.")
    rn=api("PATCH","/v2/inAppPurchases/"+iid,{"data":{"type":"inAppPurchases","id":iid,"attributes":{"reviewNote":n}}})
    out.append("%s note %s"%(pid,rn.status_code))
    f=os.path.join(d,pid+".png")
    if not os.path.exists(f): out.append(pid+" nofile"); continue
    ex=api("GET","/v2/inAppPurchases/%s/appStoreReviewScreenshot"%iid)
    if ex.status_code==200 and ex.json().get("data"):
        a=ex.json()["data"]["attributes"]
        out.append("%s has shot state=%s"%(pid,(a.get("assetDeliveryState") or {}).get("state"))); continue
    data=open(f,"rb").read()
    r=api("POST","/v1/inAppPurchaseAppStoreReviewScreenshots",{"data":{"type":"inAppPurchaseAppStoreReviewScreenshots","attributes":{"fileName":pid+".png","fileSize":len(data)},"relationships":{"inAppPurchaseV2":{"data":{"type":"inAppPurchases","id":iid}}}}})
    if r.status_code>=300:
        out.append("%s create %s %s"%(pid,r.status_code,r.text[:100])); continue
    j=r.json()["data"]
    for op in j["attributes"]["uploadOperations"]:
        h={x["name"]:x["value"] for x in op["requestHeaders"]}
        rr=requests.request(op["method"],op["url"],headers=h,data=data[op["offset"]:op["offset"]+op["length"]],timeout=120)
        if rr.status_code>=300: out.append("%s put %s"%(pid,rr.status_code))
    c=api("PATCH","/v1/inAppPurchaseAppStoreReviewScreenshots/"+j["id"],{"data":{"type":"inAppPurchaseAppStoreReviewScreenshots","id":j["id"],"attributes":{"uploaded":True,"sourceFileChecksum":hashlib.md5(data).hexdigest()}}})
    out.append("%s commit %s %s"%(pid,c.status_code,"" if c.status_code<300 else c.text[:100]))
print("::warning::"+" | ".join(out))
