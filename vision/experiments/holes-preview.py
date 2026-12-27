"""Yerel CSV'den altı örneği denetim için karşılaştır. Görselleri depoya yazma."""
from pathlib import Path
import ast
import csv
import sys
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

source = Path.home() / "Datasets/HugoBoss_Demo/fabric-defect-p3-v1/train/images"
with open(sys.argv[1], encoding="utf8") as f:
    rows = list(csv.DictReader(f))
canvas = Image.new("RGB",(1080,820),"#f4f6fa")
draw = ImageDraw.Draw(canvas)
font = "/System/Library/Fonts/Supplemental/Arial.ttf"
title = ImageFont.truetype(font,26)
body = ImageFont.truetype(font,18)
small = ImageFont.truetype(font,15)
draw.text((22,16),"Delik konumu  /  grey-r18-v3-loc1",font=title,fill="#152641")
draw.text((22,58),"Yeşil: veri seti etiketi",font=body,fill="#007852")
draw.text((263,58),"Kırmızı: modelin kutuları",font=body,fill="#ca2438")
for k,i in enumerate([50,26,18,41,88,89]):
    row=rows[i]
    x,y=22+k%3*350,96+k//3*335
    a=cv2.imread(str(source/row['file']))
    h,w=a.shape[:2]
    scale=min(330/w,244/h)
    w,h=round(w*scale),round(h*scale)
    left,top=x+(330-w)//2,y+(244-h)//2
    canvas.paste(Image.fromarray(cv2.cvtColor(cv2.resize(a,(w,h)),cv2.COLOR_BGR2RGB)),(left,top))
    for box,color in [(ast.literal_eval(row['target']),'#00cf78')]+[(b,'#ec203e') for b in ast.literal_eval(row['predicted'])]:
        u,v,s,t=box
        draw.rectangle([left+u*w,top+v*h,left+(u+s)*w,top+(v+t)*h],outline=color,width=2)
    label=['Açık dokuma','Koyu delik','Geniş kutu','Denim','Açık renkli iz','Kenara yakın'][k]
    draw.text((x,y+254),label,font=body,fill='#152641')
    draw.text((x,y+281),f"Örnek {i+1:02d}    IoU {float(row['iou']):.2f}    Kutu {row['boxes']}",font=small,fill='#43556c')
draw.text((22,788),"Kaynak: Pulak Deb Roy · Fabric Defect Detection P3 v1 · CC BY 4.0 · Ölçek ve kutular eklendi.",font=small,fill="#455974")
canvas.save(sys.argv[2])
