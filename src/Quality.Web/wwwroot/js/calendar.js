(() => {
    const locale=document.documentElement.lang==="en"?"en-GB":"tr-TR";
    const dateOf=iso=>new Date(iso+"T12:00:00Z");
    const iso=date=>date.toISOString().slice(0,10);
    const fmt=(date,opts)=>date.toLocaleDateString(locale,{...opts,timeZone:"UTC"});
    const label=value=>value?fmt(dateOf(value),{day:"numeric",month:"long",year:"numeric"}):t("Tarih seç");
    const today=new Intl.DateTimeFormat("sv-SE",{timeZone:"Europe/Istanbul"}).format(new Date());
    const icon='<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" aria-hidden="true"><rect x="3" y="5" width="18" height="16" rx="3"/><path d="M7 3v4m10-4v4M3 10h18"/></svg>';
    function build(inputs,host) {
        const range=inputs.length===2;
        const root=document.createElement("div");
        root.className="month-picker";
        const fields=inputs.map(input=>{
            const button=document.createElement("button");
            button.type="button";
            button.className="date-face";
            button.innerHTML=icon+"<span></span>";
            input.hidden=true;
            input.after(button);
            button.disabled=input.readOnly;
            input.onchange=()=>button.lastElementChild.textContent=label(input.value);
            input.onchange();
            return button;
        });
        if(inputs[0].readOnly) return;
        let dialog=host;
        if(!dialog){
            dialog=document.createElement("dialog");
            dialog.className="calendar-popup";
            dialog.innerHTML='<h2></h2><button type="button" aria-label="'+t("Kapat")+'" class="bare close">×</button>';
            dialog.querySelector("h2").textContent=inputs[0].parentElement.firstChild.textContent.trim()||t("Tarih seç");
            dialog.querySelector("button").onclick=()=>dialog.close();
            document.body.append(dialog);
            dialog.append(root);
            fields[0].setAttribute("aria-haspopup","dialog");
        }else{
            dialog.classList.add("calendar-popup");
            dialog.querySelector(".dialog-actions").before(root);
        }
        let current=0, month;
        function show(index) {
            current=index;
            month=dateOf((inputs[index].value||today).slice(0,7)+"-01");
            fields.forEach((f,i)=>f.classList.toggle("active-date",!!host && index===i));
            paint();
        }
        function paint() {
            const year=month.getUTCFullYear(), m=month.getUTCMonth();
            const limits=inputs[current];
            root.innerHTML='<div class="cal-nav"><button type="button" aria-label="'+t("Önceki ay")+'">‹</button><select aria-label="'+t("Ay")+'"></select><select aria-label="'+t("Yıl")+'"></select><button type="button" aria-label="'+t("Sonraki ay")+'">›</button></div><div class="cal-days"></div>';
            const nav=root.firstElementChild, days=root.lastElementChild;
            const [prev,months,years,next]=nav.children;
            for(let i=0;i<12;i++) months.add(new Option(fmt(new Date(Date.UTC(year,i,1)),{month:"long"}),i,false,i===m));
            for(let y=Math.max(1900,year-20);y<=Math.min(9998,year+20);y++) years.add(new Option(y,y,false,y===year));
            function shift(by,focus) {
                const d=new Date(Date.UTC(+years.value,+months.value+by,1,12));
                if(d.getUTCFullYear()<1900 || d.getUTCFullYear()>9998) return;
                month=d;
                paint();
                if(focus!==undefined) root.firstElementChild.children[focus].focus();
            }
            prev.onclick=()=>shift(-1,0);
            next.onclick=()=>shift(1,3);
            months.onchange=()=>shift(0,1);
            years.onchange=()=>shift(0,2);
            for(let day=0;day<7;day++){
                const text=document.createElement("span");
                // 1 Ocak 2024 pazartesi.
                text.textContent=fmt(new Date(Date.UTC(2024,0,1+day)),{weekday:"short"});
                days.append(text);
            }
            const offset=(month.getUTCDay()+6)%7;
            const count=new Date(Date.UTC(year,m+1,0)).getUTCDate();
            for(let i=1;i<=count;i++){
                const value=iso(new Date(Date.UTC(year,m,i)));
                const cell=document.createElement("button");
                cell.type="button";
                cell.textContent=i;
                if(i===1) cell.style.gridColumnStart=offset+1;
                cell.disabled=value<(limits.min||"1900-01-01") || value>(limits.max||"9998-12-31");
                cell.dataset.date=value;
                cell.setAttribute("aria-label",label(value));
                cell.setAttribute("aria-pressed",String(inputs.some(input=>input.value===value)));
                if(range && value>inputs[0].value && value<inputs[1].value) cell.classList.add("in-span");
                if(value===today) cell.setAttribute("aria-current","date");
                cell.onclick=()=>{
                    if(range){
                        if(current===1 && value<inputs[0].value){
                            inputs[1].value=inputs[0].value;
                            inputs[0].value=value;
                        }else{
                            inputs[current].value=value;
                            if(current===0 && value>inputs[1].value) inputs[1].value=value;
                        }
                        dialog.querySelectorAll("[data-period]").forEach(b=>b.setAttribute("aria-pressed","false"));
                    }else limits.value=value;
                    inputs.forEach(f=>f.dispatchEvent(new Event("change")));
                    if(!host) return dialog.close();
                    const cursor=month;
                    show(range?1-current:0);
                    if(range){month=cursor; paint();}
                    root.querySelector('[data-date="'+value+'"]')?.focus({preventScroll:true});
                };
                days.append(cell);
            }
        }
        fields.forEach((btn,i)=>btn.onclick=()=>{
            show(i);
            if(!host) dialog.showModal();
        });
        if(host){
            host.addEventListener("toggle",()=>{if(host.open) show(0)});
            host.querySelectorAll("[data-period]").forEach(btn=>btn.addEventListener("click",()=>{
                inputs.forEach(f=>f.onchange());show(0);
            }));
            show(0);
        }
    }
    for(const dialog of document.querySelectorAll("#range,#date")){
        const dates=[...dialog.querySelectorAll("input[type=date]")];
        if(dates.length) build(dates,dialog);
    }
    for(const field of document.querySelectorAll('input[type=date]:not([hidden])')) build([field]);
})();
