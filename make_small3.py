# «أسطورة» again in the small-kid voice, with the one spelling whose take he accepted before (the third in lines_fix2).
import json
L = [dict(x) for x in json.load(open("lines_fix2.json", encoding="utf-8")) if x["id"] == "t3_2"][0]
print(L["tts"])
L["tts"] = [L["tts"][2], "أُسْطُورَة!"]
json.dump([L], open("lines_small3.json", "w", encoding="utf-8"), ensure_ascii=False, indent=1)
