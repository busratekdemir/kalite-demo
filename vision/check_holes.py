"""Yalnız yerel tanı. Test sonuçları veya yüklenen dosyalar ERP'ye yazılmaz."""
from pathlib import Path
from uuid import UUID
import argparse
import csv
import sys
import cv2
import numpy as np
from api.app.main import analyze, net, model

from experiments.loc1 import localize as old_localize
from model import data, read, root, inspect

p3 = Path.home() / "Datasets/HugoBoss_Demo/fabric-defect-p3-v1/train"


def predict(raw, baseline=False):
    if baseline:
        frame = cv2.imdecode(np.frombuffer(raw,np.uint8),cv2.IMREAD_COLOR)
        _,mask = inspect(net,model,frame)
        mask = old_localize(frame,mask)
        return [tuple(v/512 for v in box[:4]) for box in cv2.connectedComponentsWithStats(mask)[2][1:].tolist()]
    result = analyze(UUID(int=1), "fabric", raw)
    return [(r['x'],r['y'],r['width'],r['height']) for r in result['regions']]


def overlap(a,b):
    x,y,w,h = a
    u,v,s,t = b
    intersection = max(0,min(x+w,u+s)-max(x,u))*max(0,min(y+h,v+t)-max(y,v))
    return intersection/(w*h+s*t-intersection)


def real():
    for label in sorted((p3/'labels').glob('*.txt')):
        rows = [s.split() for s in label.read_text().splitlines() if s.strip()]
        if len(rows)!=1 or len(rows[0])!=5 or rows[0][0]!='0':
            continue
        x,y,w,h = map(float,rows[0][1:])
        path = p3/'images'/label.with_suffix('.jpg').name
        image = cv2.cvtColor(read(path), cv2.COLOR_BGR2GRAY)
        # Deliğin çevresinde, kutu dışındaki ince şerit.
        height,width=image.shape
        x0,y0,x1,y1=x-w/2,y-h/2,x+w/2,y+h/2
        left,top,right,bottom=round(x0*width),round(y0*height),round(x1*width),round(y1*height)
        pad=max(3,round(min(width,height)*.05))
        cover=np.zeros_like(image)
        cv2.rectangle(cover,(left,top),(right,bottom),1,-1)
        rim=cv2.dilate(cover,np.ones((2*pad+1,2*pad+1),np.uint8))-cover
        bg=np.median(image[rim>0])
        inside=image[cover>0]
        polarity='bright' if np.percentile(inside,95)-bg>bg-np.percentile(inside,5) else 'dark'
        yield 'P3',path.name,bg,polarity,min(x0,y0,1-x1,1-y1),(x0,y0,w,h),path.read_bytes()


def synthetic():
    for group,folder in [('grey',data),('yellow',root.parent/'data/wfdd-v1-yellow/WFDD/yellow_cloth')]:
        for path in sorted((folder/'test/good').glob('*.png'))[:6]:
            original=read(path)
            for color,level in [('dark',10),('bright',250)]:
                for gap in (0,2,12,232):
                    frame=original.copy()
                    hole=np.zeros((512,512),np.uint8)
                    cv2.ellipse(hole,(gap+13,256),(13,32),0,0,360,255,-1)
                    frame[hole>0]=level
                    box=tuple(v/512 for v in cv2.boundingRect(hole))
                    yield group,path.name,np.median(original),color,gap/512,box,cv2.imencode('.png',frame)[1].tobytes()



def summarize(path):
    with open(path,encoding="utf8") as handle:
        rows=list(csv.DictReader(handle))

    def show(label,items):
        print(label,len(items),sum(float(r['iou'])>=.5 for r in items),
              sum(int(r['boxes'])>0 for r in items),
              sum(float(r['iou'])>=.5 and int(r['boxes'])==1 for r in items))

    photos=[r for r in rows if r['source']=='P3']
    show("P3",photos)
    show("Açık", [r for r in photos if float(r['background'])>=170])
    show("Kenara yakın", [r for r in photos if float(r['gap'])<=.1])
    for group in ('grey','yellow'):
        for tone in ('dark','bright'):
            for gap in (0,2,12,232):
                show((group,tone,gap),[r for r in rows if r['source']==group and r['contrast']==tone
                                        and float(r['gap'])*512==gap])


if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument("--loc1", action="store_true", help="Önceki yerelleştirme mantığı")
    parser.add_argument("csv_path", nargs="?")
    args=parser.parse_args()
    if args.csv_path:
        summarize(args.csv_path)
    else:
        writer=csv.writer(sys.stdout)
        writer.writerow(['source','file','background','contrast','gap','iou','boxes','target','predicted'])
        for source in (real,synthetic):
            for group,name,bg,contrast,gap,target,raw in source():
                boxes=predict(raw, args.loc1)
                writer.writerow([group,name,bg,contrast,gap,max((overlap(target,b) for b in boxes),default=0),
                                 len(boxes),target,boxes])
