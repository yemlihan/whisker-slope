import os, re, time
import jwt, requests
KEY_ID=os.environ["ASC_KEY_ID"].strip(); ISSUER=os.environ["ASC_ISSUER_ID"].strip().strip('"')
body=re.sub(r"-----[A-Z ]+-----|\s","",os.environ["ASC_KEY_CONTENT"].strip().strip('"').replace("\\n",""))
KEY="-----BEGIN PRIVATE KEY-----\n"+"\n".join(body[i:i+64] for i in range(0,len(body),64))+"\n-----END PRIVATE KEY-----\n"
B="https://api.appstoreconnect.apple.com"
PRIV="https://canary-ocelot-737.notion.site/Whisker-Slope-Privacy-Policy-Gizlilik-Politikas-43fffd4c9ecd819bad45e4fa295bb36f"
SUP="https://canary-ocelot-737.notion.site/Whisker-Slope-Support-Destek-43fffd4c9ecd812690a6e43bcebb2032"
L={
"en-US":dict(subtitle="Cat tray race down the slope",
 promo="Hop on the tray, tap, and slide! New levels, costumes and trays are coming.",
 keywords="cat,sled,slide,runner,endless,tray,kitten,casual,3d,arcade,coins,race,snow,skate,fun",
 desc="Whisker Slope is a fun cat tray race for all ages!\n\nOur ginger cat hops onto a tray, you tap once, and the slide begins. Steer with your finger, dodge boxes and cars, grab coins, hit ramps for big speed and fly through windows onto the street below.\n\nFEATURES\n- Easy one-finger steering, super satisfying speed\n- Ramps, boost pads and turbo for epic jumps\n- 20 hand-built levels across a snowy city, with new worlds on the way\n- Upgrade your tray: speed, glide and power\n- Collect costumes with real bonuses\n- Daily rewards, chests and quests\n- 18 languages\n\nNo account needed. Free to play with optional ads and in-app purchases."),
"tr":dict(subtitle="Kedinin tepsiyle yamaç yarışı",
 promo="Tepsiye atla, dokun ve kay! Yeni bölümler, kostümler ve tepsiler geliyor.",
 keywords="kedi,kayak,kayma,koşu,sonsuz,tepsi,yavru,eğlence,3d,arcade,altın,yarış,kar,kaykay,oyun",
 desc="Whisker Slope, her yaşa uygun eğlenceli bir kedi tepsi yarışı!\n\nSarman kedimiz tepsiye atlar, sen bir kez dokunursun ve kayma başlar. Parmağınla yönlendir, kutulardan ve arabalardan kaç, altın topla, rampalarla büyük hız kazan ve pencerelerden aşağıdaki sokağa uç.\n\nÖZELLİKLER\n- Tek parmakla kolay kontrol, doyurucu hız hissi\n- Rampalar, hız pedleri ve turbo ile müthiş sıçramalar\n- Karlı şehirde 20 özenle hazırlanmış bölüm, yeni dünyalar yolda\n- Tepsini geliştir: hız, kayganlık ve güç\n- Gerçek bonus veren kostümler topla\n- Günlük ödüller, sandıklar ve görevler\n- 18 dil desteği\n\nHesap gerekmez. Oynaması ücretsiz; isteğe bağlı reklam ve uygulama içi satın alımlar içerir."),
}
def api(m,p,j=None,params=None):
    t=jwt.encode({"iss":ISSUER,"exp":int(time.time())+1100,"aud":"appstoreconnect-v1"},KEY,algorithm="ES256",headers={"kid":KEY_ID,"typ":"JWT"})
    return requests.request(m,B+p,headers={"Authorization":"Bearer "+t,"Content-Type":"application/json"},json=j,params=params,timeout=60)
def err(r):
    try: return r.json()["errors"][0].get("detail","")[:110]
    except Exception: return r.text[:80]
out=[]
app=api("GET","/v1/apps",params={"filter[bundleId]":"com.yemlihan.whiskerslope"}).json()["data"][0]["id"]
# version localizations
vers=api("GET","/v1/apps/%s/appStoreVersions"%app,params={"limit":5}).json().get("data",[])
ed=[v for v in vers if v["attributes"].get("appStoreState") in ("PREPARE_FOR_SUBMISSION","DEVELOPER_REJECTED","REJECTED","METADATA_REJECTED")]
if ed:
    vid=ed[0]["id"]
    have={l["attributes"]["locale"]:l["id"] for l in api("GET","/v1/appStoreVersions/%s/appStoreVersionLocalizations"%vid).json().get("data",[])}
    for loc,t in L.items():
        a=dict(description=t["desc"],keywords=t["keywords"],promotionalText=t["promo"],supportUrl=SUP)
        if loc in have:
            r=api("PATCH","/v1/appStoreVersionLocalizations/"+have[loc],{"data":{"type":"appStoreVersionLocalizations","id":have[loc],"attributes":a}})
        else:
            a["locale"]=loc
            r=api("POST","/v1/appStoreVersionLocalizations",{"data":{"type":"appStoreVersionLocalizations","attributes":a,"relationships":{"appStoreVersion":{"data":{"type":"appStoreVersions","id":vid}}}}})
        out.append("ver %s %s %s"%(loc,r.status_code,"" if r.status_code<300 else err(r)))
else: out.append("no editable version: "+",".join(v["attributes"].get("appStoreState","?") for v in vers))
# app info localizations (subtitle, privacy url)
infos=api("GET","/v1/apps/%s/appInfos"%app).json().get("data",[])
for i in infos:
    have={l["attributes"]["locale"]:l["id"] for l in api("GET","/v1/appInfos/%s/appInfoLocalizations"%i["id"]).json().get("data",[])}
    for loc,t in L.items():
        a=dict(subtitle=t["subtitle"],privacyPolicyUrl=PRIV)
        if loc in have:
            r=api("PATCH","/v1/appInfoLocalizations/"+have[loc],{"data":{"type":"appInfoLocalizations","id":have[loc],"attributes":a}})
        else:
            a["locale"]=loc; a["name"]="Whisker Slope"
            r=api("POST","/v1/appInfoLocalizations",{"data":{"type":"appInfoLocalizations","attributes":a,"relationships":{"appInfo":{"data":{"type":"appInfos","id":i["id"]}}}}})
        out.append("info %s %s %s"%(loc,r.status_code,"" if r.status_code<300 else err(r)))
print("::warning::"+" | ".join(out))
