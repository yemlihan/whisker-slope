import os, re, time, json
import jwt, requests
KEY_ID=os.environ["ASC_KEY_ID"].strip(); ISSUER=os.environ["ASC_ISSUER_ID"].strip().strip('"')
body=re.sub(r"-----[A-Z ]+-----|\s","",os.environ["ASC_KEY_CONTENT"].strip().strip('"').replace("\\n",""))
KEY="-----BEGIN PRIVATE KEY-----\n"+"\n".join(body[i:i+64] for i in range(0,len(body),64))+"\n-----END PRIVATE KEY-----\n"
B="https://api.appstoreconnect.apple.com"
def api(m,p,j=None,params=None):
    t=jwt.encode({"iss":ISSUER,"exp":int(time.time())+1100,"aud":"appstoreconnect-v1"},KEY,algorithm="ES256",headers={"kid":KEY_ID,"typ":"JWT"})
    return requests.request(m,B+p,headers={"Authorization":"Bearer "+t,"Content-Type":"application/json"},json=j,params=params,timeout=60)
def err(r):
    try: return "; ".join(e.get("detail","")[:140] for e in r.json()["errors"][:2])
    except Exception: return r.text[:100]
out=[]
app=api("GET","/v1/apps",params={"filter[bundleId]":"com.yemlihan.whiskerslope"}).json()["data"][0]["id"]
# content rights
r=api("PATCH","/v1/apps/"+app,{"data":{"type":"apps","id":app,"attributes":{"contentRightsDeclaration":"DOES_NOT_USE_THIRD_PARTY_CONTENT"}}})
out.append("rights %s %s"%(r.status_code,"" if r.status_code<300 else err(r)))
infos=api("GET","/v1/apps/%s/appInfos"%app).json().get("data",[])
for i in infos:
    iid=i["id"]
    # category
    r=api("PATCH","/v1/appInfos/"+iid,{"data":{"type":"appInfos","id":iid,"relationships":{"primaryCategory":{"data":{"type":"appCategories","id":"GAMES"}},"primarySubcategoryOne":{"data":{"type":"appCategories","id":"GAMES_CASUAL"}},"primarySubcategoryTwo":{"data":{"type":"appCategories","id":"GAMES_ACTION"}}}}})
    out.append("category %s %s"%(r.status_code,"" if r.status_code<300 else err(r)))
    # age rating
    g=api("GET","/v1/appInfos/%s/ageRatingDeclaration"%iid)
    if g.status_code!=200: out.append("age get %s %s"%(g.status_code,err(g))); continue
    d=g.json()["data"]; cur=d["attributes"]
    ENUM=["alcoholTobaccoOrDrugUseOrReferences","contests","gamblingSimulated","gunsOrOtherWeapons","horrorOrFearThemes","matureOrSuggestiveThemes","medicalOrTreatmentInformation","profanityOrCrudeHumor","sexualContentGraphicAndNudity","sexualContentOrNudity","violenceCartoonOrFantasy","violenceRealistic","violenceRealisticProlongedGraphicOrSadistic"]
    BOOL=["gambling","healthOrWellnessTopics","lootBox","messagingAndChat","parentalControls","ageAssurance","unrestrictedWebAccess","userGeneratedContent","sharedLocation","socialMedia","socialMediaAgeRestricted","datingAndRelationships"]
    attrs={k:"NONE" for k in ENUM if k in cur}
    attrs.update({k:False for k in BOOL if k in cur})
    if "advertising" in cur: attrs["advertising"]=True
    miss=[k for k,v in cur.items() if v is None and k not in attrs and not k.startswith(("ageRatingOverride","koreaAge","gracRating","developerAge","kidsAge"))]
    out.append("unset "+",".join(miss))
    r=api("PATCH","/v1/ageRatingDeclarations/"+d["id"],{"data":{"type":"ageRatingDeclarations","id":d["id"],"attributes":attrs}})
    out.append("age %s %s keys=%d"%(r.status_code,"" if r.status_code<300 else err(r),len(attrs)))
    if r.status_code<300: out.append("rating "+str(r.json()["data"]["attributes"].get("appStoreAgeRating")))
print("::warning::"+" | ".join(out))
