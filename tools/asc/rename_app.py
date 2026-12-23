import os, sys, re, time, json
import jwt, requests
KEY_ID=os.environ["ASC_KEY_ID"].strip(); ISSUER=os.environ["ASC_ISSUER_ID"].strip().strip('"')
body=re.sub(r"-----[A-Z ]+-----|\s","",os.environ["ASC_KEY_CONTENT"].strip().strip('"').replace("\\n",""))
KEY="-----BEGIN PRIVATE KEY-----\n"+"\n".join(body[i:i+64] for i in range(0,len(body),64))+"\n-----END PRIVATE KEY-----\n"
NEW="Whisker Slope"
B="https://api.appstoreconnect.apple.com"
def api(m,p,j=None,params=None):
    t=jwt.encode({"iss":ISSUER,"exp":int(time.time())+1100,"aud":"appstoreconnect-v1"},KEY,algorithm="ES256",headers={"kid":KEY_ID,"typ":"JWT"})
    return requests.request(m,B+p,headers={"Authorization":"Bearer "+t,"Content-Type":"application/json"},json=j,params=params,timeout=60)
out=[]
app=api("GET","/v1/apps",params={"filter[bundleId]":"com.yemlihan.whiskerslope"}).json()["data"][0]["id"]
infos=api("GET","/v1/apps/%s/appInfos"%app).json().get("data",[])
for i in infos:
    out.append("info %s state=%s"%(i["id"][:6],i["attributes"].get("appStoreState")))
    r=api("GET","/v1/appInfos/%s/appInfoLocalizations"%i["id"])
    for l in r.json().get("data",[]):
        rr=api("PATCH","/v1/appInfoLocalizations/"+l["id"],{"data":{"type":"appInfoLocalizations","id":l["id"],"attributes":{"name":NEW}}})
        e=""
        if rr.status_code not in (200,201):
            try: e=rr.json()["errors"][0].get("detail","")[:120]
            except Exception: e=rr.text[:80]
        out.append("%s %s -> %s %s"%(l["attributes"]["locale"],l["attributes"].get("name"),rr.status_code,e))
print("::warning::"+" | ".join(out))
