import os, re, time
import jwt, requests
KEY_ID=os.environ["ASC_KEY_ID"].strip(); ISSUER=os.environ["ASC_ISSUER_ID"].strip().strip('"')
body=re.sub(r"-----[A-Z ]+-----|\s","",os.environ["ASC_KEY_CONTENT"].strip().strip('"').replace("\\n",""))
KEY="-----BEGIN PRIVATE KEY-----\n"+"\n".join(body[i:i+64] for i in range(0,len(body),64))+"\n-----END PRIVATE KEY-----\n"
B="https://api.appstoreconnect.apple.com"
def api(p,params=None):
    t=jwt.encode({"iss":ISSUER,"exp":int(time.time())+1100,"aud":"appstoreconnect-v1"},KEY,algorithm="ES256",headers={"kid":KEY_ID,"typ":"JWT"})
    return requests.get(B+p,headers={"Authorization":"Bearer "+t},params=params,timeout=60).json()
app=api("/v1/apps",{"filter[bundleId]":"com.yemlihan.whiskerslope"})["data"][0]["id"]
r=api("/v1/builds",{"filter[app]":app,"sort":"-uploadedDate","limit":6})
out=[]
for b in r.get("data",[]):
    a=b["attributes"]
    out.append("build %s %s expired=%s uploaded=%s"%(a.get("version"),a.get("processingState"),a.get("expired"),a.get("uploadedDate","")[:16]))
print("::warning::"+" | ".join(out))
# 1798026468
# 1798026561
# 1798031085
