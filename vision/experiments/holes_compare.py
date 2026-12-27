"""Önceki ve yeni CSV'yi aynı dosya, sıra ve koordinatlarla yan yana göster."""
import ast
import base64
import csv
import html
import sys
import io
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont
from check_holes import real, synthetic

def load(path):
    with open(path,encoding="utf8") as f:
        return list(csv.DictReader(f))


def rects(row):
    return ast.literal_eval(row['predicted'])


def markup(boxes, color):
    return ''.join(f'<i style="border-color:{color};left:{x*100}%;top:{y*100}%;width:{w*100}%;height:{h*100}%"></i>'
                   for x,y,w,h in boxes)


def label(row):
    return f"IoU {float(row['iou']):.2f}   ·   {row['boxes']} kutu".replace(".",",")


def write_page(old, new, folder):
    page = ['''<!doctype html><html lang="tr"><meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Delik konumu · Kutu karşılaştırması</title>
<style>
*{box-sizing:border-box}body{max-width:1260px;padding:0 16px;margin:auto;font:16px system-ui;color:#153046;background:#f3f6fa}
header{position:sticky;top:0;z-index:2;background:#f3f6fa;padding:14px 0;border-bottom:1px solid #bcc9d4}
h1{font-size:24px;margin:0}button{border:1px solid #cad4e1;background:white;border-radius:6px;margin:3px;padding:8px;cursor:pointer}button.active{background:#143655;color:white}
article{background:white;padding:16px;margin:16px 0;border-radius:10px}h2{font-size:17px;margin:0 0 10px}
section{display:grid;grid-template-columns:repeat(3,1fr);gap:12px}figure{min-width:0;margin:0;text-align:center}
img{display:block;max-width:100%;max-height:410px}div{position:relative;display:inline-block;vertical-align:middle;max-width:100%}
i{position:absolute;border:2px solid;box-shadow:0 0 1px #222;pointer-events:none}figcaption{padding:6px;font-size:14px}
p{font-size:14px;margin:8px 0}details{overflow-wrap:anywhere;font-size:13px}
@media(max-width:680px){section{grid-template-columns:1fr}header{position:static}img{max-height:330px}}
</style><header><h1>Delik konumu · 193 kare</h1>
<p>Yeşil veri etiketi, kırmızı önceki tahmin, mavi yeni tahmin. En iyi kutuda IoU ≥ 0,50 eşleşme sayıldı.</p>
<nav></nav></header>''']
    frames = list(real()) + list(synthetic())
    if len(frames)!=len(old) or len(old)!=len(new):
        raise ValueError('Kare sayıları farklı')
    for i,(a,b,frame) in enumerate(zip(old,new,frames),1):
        if any(a[k]!=b[k] for k in ('file','target','source','background','contrast','gap')):
            raise ValueError(f'{i} numaralı kayıt farklı')
        group,name,bg,tone,gap,target,raw=frame
        if (group,name,target)!=(a['source'],a['file'],ast.literal_eval(a['target'])):
            raise ValueError(f'{i} numaralı görüntü değişti')
        tags=['Tümü']
        if group=='P3':
            tags.append('Fotoğraf')
            if bg>=170:
                tags.append('Açık zemin')
            if gap<=.1:
                tags.append('Kenar')
            if tone=='bright':
                tags.append('Açık iz')
            if float(b['iou'])<.5:
                tags.append('Kaçan')
            description='P3 fotoğrafı · '+ ' / '.join(tags[2:]) if len(tags)>2 else 'P3 fotoğrafı'
        else:
            tags.append('Yapay')
            fabric='Gri' if group=='grey' else 'Sarı'
            shade='açık' if tone=='bright' else 'koyu'
            description=f'{fabric} zemin · yapay {shade} iz · soldan {round(gap*512)} px'
        page.append(f'<article data-tags="{"|".join(tags)}"><h2>{i:02d} · {description}</h2><section>')
        preview = Image.open(io.BytesIO(raw)).convert("RGB")
        preview.thumbnail((900,900), Image.Resampling.LANCZOS)
        buffer = io.BytesIO()
        preview.save(buffer,format="JPEG",quality=92)
        encoded = base64.b64encode(buffer.getvalue()).decode()
        mime="jpeg"
        for title,boxes,color in [('Etiket',[target],'#00c776'),('loc1 · '+label(a),rects(a),'#fa2342'),
                                  ('loc2 · '+label(b),rects(b),'#008bff')]:
            page.append(f'<figure><figcaption>{title}</figcaption><div><img loading="lazy" alt="{title}" src="data:image/{mime};base64,{encoded}">{markup(boxes,color)}</div></figure>')
        page.append(f'</section><details><summary>Dosya ve koordinatlar</summary>{html.escape(name)}<br>Sol, üst, genişlik, yükseklik (0–1)<br>Etiket {target}<br>loc1 {rects(a)}<br>loc2 {rects(b)}</details></article>')
    page.append('''<footer><a href="https://www.kaggle.com/datasets/pulakdroy/fabric-defect-without-augmentation">Pulak Deb Roy · P3 v1</a> · <a href="https://creativecommons.org/licenses/by/4.0/">CC BY 4.0</a> · Ölçek, önizleme sıkıştırması ve kutular eklendi. <a href="https://github.com/cqylunlun/GLASS">WFDD</a> gri ve sarı karelere elips eklendi. 97 fotoğraf geliştirmede incelendi.</footer>
<script>
const cards=[...document.querySelectorAll("article")];
for(const key of ["Tümü","Fotoğraf","Açık zemin","Kenar","Açık iz","Kaçan","Yapay"]){
 const button=document.createElement("button");
 const matches=cards.filter(c=>c.dataset.tags.split("|").includes(key));
 button.textContent=key+" ("+matches.length+")";
 button.onclick=()=>{cards.forEach(c=>c.hidden=!matches.includes(c));
 document.querySelectorAll("button").forEach(b=>b.classList.toggle("active",b===button));window.scrollTo(0,0)};
 document.querySelector("nav").append(button);
}
document.querySelector("button").click()
</script></html>''')
    (folder/'delik-karsilastirma.html').write_text('\n'.join(page),encoding='utf8')


def sheet(old,new,folder,indices,name,title):
    from check_holes import p3
    source=p3/"images"
    canvas=Image.new('RGB',(1200,1340),'#f3f6fa')
    draw=ImageDraw.Draw(canvas)
    def font(size,bold=False):
        return ImageFont.truetype('/System/Library/Fonts/Supplemental/Arial'+(' Bold' if bold else '')+'.ttf',size)
    navy='#142b45'
    draw.text((26,18),title,font=font(28,True),fill=navy)
    draw.text((26,62),'Aynı kareler  /  Konum eşleşmesi için IoU en az 0,50 olmalı.',font=font(18),fill='#475a71')
    colors=['#00865a','#cf163e','#006ed0']
    for j,heading in enumerate(['Veri etiketi','Önce  ·  loc1','Sonra  ·  loc2']):
        draw.text((28+390*j,108),heading,font=font(21,True),fill=colors[j])
    for k,i in enumerate(indices):
        a,b=old[i-1],new[i-1]
        img=Image.open(source/a['file']).convert('RGB')
        factor=min(368/img.width,235/img.height)
        w,h=round(img.width*factor),round(img.height*factor)
        img=img.resize((w,h),Image.Resampling.LANCZOS)
        y=146+k*290
        draw.rounded_rectangle((15,y-6,1185,y+272),radius=10,fill='white')
        for j,boxes in enumerate(([ast.literal_eval(a['target'])],rects(a),rects(b))):
            x=28+390*j
            left,top=x+(368-w)//2,y+(235-h)//2
            canvas.paste(img,(left,top))
            for u,v,s,t in boxes:
                bounds=(left+u*w,top+v*h,left+(u+s)*w,top+(v+t)*h)
                draw.rectangle(bounds,outline=['#00d68b','#ff1641','#0085ff'][j],width=2)
            caption=f'Fotoğraf {i:02d}' if j==0 else label((a,b)[j-1])
            draw.text((x+184,y+252),caption,font=font(17,j==0),anchor='mm',fill=navy)
    draw.text((25,1310),'Pulak Deb Roy · Fabric Defect Detection P3 v1 · CC BY 4.0 · Ölçek ve kutular eklendi.',font=font(15),fill='#465974')
    canvas.save(folder/name)


if __name__=='__main__':
    before,after=map(load,sys.argv[1:3])
    destination=Path(sys.argv[3])
    destination.mkdir(parents=True,exist_ok=True)
    write_page(before,after,destination)
    sheet(before,after,destination,[22,51,90,27],'acik.png','Açık renkli kumaşta delik konumu')
    sheet(before,after,destination,[1,42,89,92],'kenar.png','Görüntü kenarına yakın delikler')
    sheet(before,after,destination,[19,27,51,90],'onceki-a.png','Önceki örnekler  /  1')
    sheet(before,after,destination,[42,89,48,53],'onceki-b.png','Önceki örnekler  /  2')
