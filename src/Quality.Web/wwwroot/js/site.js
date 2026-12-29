"use strict";
const byId = id => document.getElementById(id);
// Türkçe metin anahtardır. Sözlük yalnız İngilizce sayfada doludur.
const texts = JSON.parse(byId("texts")?.textContent || "{}");
const t = text => texts[text] ?? text;
const all = selector => Array.from(document.querySelectorAll(selector));

function setupNavigation() {
    const mobile = matchMedia("(max-width: 1050px)");
    const menu = byId("menuToggle");
    const scrim = document.querySelector(".scrim");
    function toggle(open) {
        document.body.classList.toggle("collapsed", !mobile.matches && !open);
        document.body.classList.toggle("mobile-open", mobile.matches && open);
        scrim.hidden = !mobile.matches || !open;
        byId("sidebar").inert = !open;
        document.querySelector(".workspace").inert = !scrim.hidden;
        menu.setAttribute("aria-expanded", String(open));
        if (!scrim.hidden) byId("sidebar").querySelector("a").focus();
    }
    toggle(!mobile.matches);
    mobile.addEventListener("change", () => toggle(!mobile.matches));
    menu.onclick = () => toggle(menu.getAttribute("aria-expanded") !== "true");
    scrim.onclick = () => { toggle(false); menu.focus(); };
    document.addEventListener("keydown", e => {
        if (e.key === "Escape" && !document.querySelector("dialog[open]") && !scrim.hidden) scrim.click();
        if (byId("term") && (e.ctrlKey || e.metaKey) && e.key.toLowerCase() === "k") {
            e.preventDefault();
            if (!scrim.hidden) scrim.click();
            document.querySelector(".search").click();
        }
    });
    const term = byId("term");
    if (term) term.oninput = () => {
        const query = term.value.trim().toUpperCase();
        const rows = all("[data-serial]");
        for (const row of rows) row.hidden = !row.dataset.serial.toUpperCase().includes(query);
        byId("emptySearch").hidden = rows.some(row => !row.hidden);
    };
    if (term) term.onkeydown = e => {
        if (e.key === "Enter") { e.preventDefault(); document.querySelector("[data-serial]:not([hidden])")?.click(); }
    };
    for (const dialog of all("dialog")) {
        const close = byId("dismiss").content.firstElementChild.cloneNode(true);
        close.onclick = () => dialog.close();
        dialog.append(close);
        dialog.onclick = e => {
            const box = dialog.getBoundingClientRect();
            if (e.target === dialog && (e.clientX < box.left || e.clientX > box.right ||
                e.clientY < box.top || e.clientY > box.bottom)) dialog.close();
        };
    }
    for (const button of all("[data-open]")) button.onclick = () => {
        document.querySelector("dialog[open]")?.close();
        if (button.dataset.open === "search") { term.value = ""; term.oninput(); }
        byId(button.dataset.open).showModal();
    };
    for (const tr of all(".checks tbody tr")) tr.onclick = e => {
        if (!e.target.closest("button")) tr.querySelector(".row-open").click();
    };
    if (byId("shift")) byId("shift").onchange = e => e.target.form.requestSubmit();
    const status = byId("status");
    if (!status) return;
    function filter() {
        const download = document.querySelector("a[download]");
        const url = new URL(download.href);
        url.searchParams.set("status", status.value);
        download.href = url;
        const rows = all(".checks tbody tr");
        for (const row of rows) {
            row.hidden = status.value === "defects" ? Number(row.dataset.defects) === 0
                : !!status.value && status.value !== row.dataset.status;
        }
        byId("no-records").hidden = rows.some(row => !row.hidden);
    }
    status.value = location.hash.slice(1);
    if (!status.value) status.value = "";
    filter();
    status.onchange = () => {
        history.replaceState(null, "", location.pathname + location.search + (status.value ? "#" + status.value : ""));
        filter();
    };
}

function setupPlot(plot) {
    const counts = plot.dataset.counts.split(",").map(Number);
    const hour = n => String(Number(plot.dataset.start) + n).padStart(2,"0") + ":00";
    const mode = byId("mode");
    function draw() {
        const values = [0];
        for (const n of counts) values.push(n + (mode.selectedIndex === 0 ? values.at(-1) : 0));
        const step = Math.ceil(Math.max(...values) / 5) || 1;
        const max = Math.max(1, Math.ceil(Math.max(...values) / step)) * step;
        const x = i => 100 * i / counts.length;
        const y = n => n / max * 100;
        const path = values.map((n,i) => x(i)+","+(100-y(n))).join(" ");
        plot.replaceChildren();
        const add = (cls, left, bottom, text) => {
            const item = document.createElement("div");
            item.className = cls;
            item.style.left = left + "%";
            if (bottom != null) item.style.bottom = bottom + "%";
            if (text !== undefined) item.textContent = text;
            plot.append(item);
            return item;
        };
        for (let n = 0; n <= max; n += step) {
            const label = document.createElement("span");
            label.textContent = n;
            add("gridline",0,y(n)).append(label);
        }
        plot.insertAdjacentHTML("beforeend", `<svg viewBox="0 0 100 100" preserveAspectRatio="none" aria-hidden="true">
          <defs><linearGradient id="shade" x1="0" x2="0" y1="0" y2="1">
            <stop stop-color="#0a0a0a" stop-opacity=".16"/><stop offset="1" stop-color="#111" stop-opacity=".015"/>
          </linearGradient></defs>
          <polygon points="${path} 100,100 0,100" fill="url(#shade)"/>
          <polyline points="${path}" fill="none" stroke="black" stroke-width="2.4" vector-effect="non-scaling-stroke"/>
        </svg>`);
        const interval = Math.max(1,Math.ceil(counts.length * 48 / plot.clientWidth));
        values.forEach((n,i) => {
            if (i === counts.length || (i%interval === 0 && (counts.length-i)*plot.clientWidth/counts.length >= 43))
                add("tick",x(i),null,hour(i));
            const point = add("point",x(i),y(n));
            point.tabIndex = 0;
            const hint = document.createElement("span");
            hint.textContent = (mode.selectedIndex && i > 0 ? hour(i-1)+"–" : "") + hour(i)+" · "+n+" "+t("set");
            point.setAttribute("aria-label",hint.textContent);
            point.append(hint);
        });
    }
    mode.onchange = draw;
    new ResizeObserver(draw).observe(plot);
}
if (byId("sidebar")) setupNavigation();
// Analiz sürerken sayfa kendini yeniler. İçerik kuralı satır içi betiğe izin vermez.
const waiting = document.querySelector("[data-reload]");
if (waiting) setTimeout(() => location.reload(), Number(waiting.dataset.reload));
if (byId("plot")) setupPlot(byId("plot"));

for (const button of all("[data-delete]")) button.onclick = () => {
    const dialog = byId("confirmDelete");
    byId("deleteTitle").textContent = button.dataset.title;
    dialog.querySelector("[name=id]").value = button.dataset.delete;
    dialog.querySelector("[name=kind]").value = button.dataset.kind;
    dialog.showModal();
};
if (byId("cancelDelete")) byId("cancelDelete").onclick = () => byId("confirmDelete").close();
const quick = document.querySelector(".quick");
if (quick) quick.oninput = () => {
    const term = quick.value.trim().toLocaleLowerCase(document.documentElement.lang);
    const rows = all("[data-search]");
    for (const row of rows) row.hidden = !row.dataset.search.toLocaleLowerCase(document.documentElement.lang).includes(term);
    byId("nothing").hidden = rows.some(x => !x.hidden);
};
for (const cell of all("[data-day]")) cell.onclick = () => {
    for (const row of all("[data-detail]")) row.hidden = row.dataset.detail !== cell.dataset.day;
    for (const day of all(".day")) day.setAttribute("aria-pressed", String(day.dataset.day === cell.dataset.day));
    for (const load of all(".load")) load.classList.toggle("selected",load.dataset.day === cell.dataset.day);
};
if (byId("orderPicker")) byId("orderPicker").onchange = e => location.assign(e.target.value);

for(const filter of all(".selectors select")) filter.onchange=()=>filter.form.requestSubmit();

// Günlük değerlerin arasındaki eğri, iki ölçümün sınırlarının dışına çıkmaz.
function areaChart(root, index) {
    const spark=root.classList.contains("spark");
    const values=root.dataset.values.split(",").map(Number);
    const count=values.length;
    const high=Math.max(...values,1);
    const step=Math.max(1,Math.ceil(high/5/(high>40?5:1))*(high>40?5:1));
    const peak=spark ? high : step*5;
    const low=spark ? Math.max(0,Math.min(...values)-high*.18) : 0;
    const points=values.map((v,i)=>[
        count===1 ? 50 : spark ? 100*i/(count-1) : 100*(i+.5)/count,
        (spark?88:100)-(v-low)/(peak-low)*(spark?78:100)
    ]);
    let path="M"+points[0].join(",");
    for(let i=1;i<count;i++) {
        const [x,y]=points[i], [prev,py]=points[i-1];
        const m=(x+prev)/2;
        path+=' C'+m+' '+py+' '+m+' '+y+' '+x+' '+y;
    }
    if(count===1 && spark) { root.hidden=true; return; }
    const id="fill-"+index;
    const svg=spark ? root : document.createElementNS("http://www.w3.org/2000/svg","svg");
    svg.setAttribute("preserveAspectRatio","none");
    svg.setAttribute("viewBox","0 0 100 100");
    svg.setAttribute("aria-hidden","true");
    svg.innerHTML='<defs><linearGradient id="'+id+'" x1="0" x2="0" y1="0" y2="1"><stop stop-color="currentColor" stop-opacity=".27"/><stop offset="100%" stop-color="currentColor" stop-opacity=".025"/></linearGradient></defs>'+
        '<path fill="url(#'+id+')" d="'+path+' L'+points[count-1][0]+' 100 L'+points[0][0]+' 100 Z"/>'+
        '<path fill="none" stroke="currentColor" vector-effect="non-scaling-stroke" stroke-width="'+(spark?2.4:3.2)+'" d="'+path+'"/>';
    if(spark) return;
    root.style.minWidth=Math.max(210, count*(count>=10?39:48))+'px';
    for(let i=0;i<=5;i++){
        const grid=document.createElement("span");
        grid.className="axis";
        grid.style.bottom=i*20+"%";
        grid.innerHTML="<span>"+(i*step)+"</span>";
        root.append(grid);
    }
    root.append(svg);
    root.querySelectorAll(".data-point").forEach((p,i)=>{
        p.style.left=points[i][0]+"%";
        p.style.setProperty("--height",points[i][1]+"%");
    });
}
all("svg.spark,.series").forEach(areaChart);

for (const button of all("[data-period]")) button.onclick=()=>{
    const form=button.form;
    const d=new Date(form.elements.from.value+"T12:00:00Z");
    if(isNaN(d)) return;
    const kind=button.dataset.period;
    if(kind==="week") d.setUTCDate(d.getUTCDate()-(d.getUTCDay()+6)%7);
    if(kind==="month") d.setUTCDate(1);
    if(kind==="year") d.setUTCMonth(0,1);
    form.elements.from.value=d.toISOString().slice(0,10);
    if(kind==="week") d.setUTCDate(d.getUTCDate()+6);
    if(kind==="month") d.setUTCMonth(d.getUTCMonth()+1,0);
    if(kind==="year") d.setUTCMonth(11,31);
    form.elements.to.value=d.toISOString().slice(0,10);
    for(const preset of form.querySelectorAll("[data-period]")) preset.setAttribute("aria-pressed",String(preset===button));
};
const moreFilters=byId("moreFilters");
if(moreFilters) moreFilters.onclick=()=>{
    const extras=moreFilters.form.querySelector(".extras");
    extras.hidden=!extras.hidden;
    moreFilters.setAttribute("aria-expanded",String(!extras.hidden));
};
for(const row of all("[data-info]")) row.onclick=()=>{
    const info=JSON.parse(row.dataset.info);
    const dialog=byId("record-detail");
    dialog.querySelector("h2").textContent=info.Serial+" · "+row.querySelector(".state").textContent;
    dialog.querySelector("a.primary").href=info.link;
    const gallery=dialog.querySelector(".pair-images");
    gallery.replaceChildren();
    function picture(element,caption) {
        const fig=document.createElement("figure"), label=document.createElement("figcaption");
        label.textContent=caption;
        fig.append(element,label);
        gallery.append(fig);
    }
    picture(row.querySelector(".photo").cloneNode(true),row.querySelector(".model-name span:last-child").firstChild.textContent);
    byId("sampleNote").hidden=!info.photos.some(p=>p.source && !p.real);
    byId("uploadNote").hidden=!info.photos.some(p=>p.real);
    for(const photo of info.photos){
        if(!photo.source){
            const text=document.createElement("p");
            text.textContent=photo.name;
            gallery.append(text);
            continue;
        }
        const img=new Image(), frame=document.createElement("div");
        img.alt=photo.name;
        img.src=photo.source;
        frame.className="marked";
        frame.append(img);
        picture(frame,photo.name+" · "+(photo.real?t("Kontrol görüntüsü"):t("Temsilî kusur örneği")));
        if(!photo.mask && !photo.boxes.length) continue;
        const toggle=document.createElement("button"), label=photo.mask?t("Kusur maskesi"):t("Kusurlu bölgeyi göster");
        toggle.className="control compact";
        toggle.textContent=label;
        toggle.setAttribute("aria-pressed","false");
        for(const [x1,y1,x2,y2] of photo.mask?[]:photo.boxes){
            const box=document.createElement("i");
            box.hidden=true;
            Object.assign(box.style,{left:x1*100+"%",top:y1*100+"%",width:(x2-x1)*100+"%",height:(y2-y1)*100+"%"});
            frame.append(box);
        }
        toggle.onclick=()=>{
            const on=toggle.getAttribute("aria-pressed")!=="true";
            toggle.setAttribute("aria-pressed",String(on));
            if(photo.mask) img.src=on?photo.mask:photo.source;
            for(const box of frame.querySelectorAll("i")) box.hidden=!on;
            toggle.textContent=on?(photo.mask?t("Kumaşa dön"):t("İşareti gizle")):label;
        };
        frame.parentElement.append(toggle);
    }
    const facts=dialog.querySelector(".facts");
    facts.replaceChildren();
    for(const [key,value] of [[t("Tarih"),info.date],[t("Hat ve operatör"),info.Line+" · "+info.Employee],[t("Parti"),info.Lot],[t("Kontrol alanı"),info.Area],[t("Kontrol sırası"),info.Sequence],[t("Düzeltme"),info.Action]]){
        if(!value) continue;
        const item=document.createElement("div"),b=document.createElement("b");
        item.className="detail-row";
        b.textContent=value;
        item.append(key,b);
        facts.append(item);
    }
    dialog.showModal();
};
document.addEventListener("error",e=>{
    if(e.target.matches?.(".sample-cell img,.pair-images img")){
        e.target.closest("figure")?.querySelector("button")?.remove();
        e.target.replaceWith(document.createTextNode(t("Görsel yok")));
    }
},true);
const stateField=document.querySelector(".edit-state [name=state]");
if(stateField){
    const reason=stateField.form.elements.reason;
    stateField.onchange=()=>{
        reason.disabled=stateField.value==="Çalışıyor";
        reason.required=!reason.disabled;
    };
    stateField.onchange();
}
// Tarayıcının dosya düğmesi kendi dilinde yazılır. Yerine seçilen dildeki düğme gösterilir.
for (const name of all("[data-file-name]")) {
    const input=name.parentElement.querySelector("input"), empty=name.textContent;
    input.onchange=()=>name.textContent=input.files.length>1 ? t("{0} dosya seçildi").replace("{0}",input.files.length) : input.files[0]?.name||empty;
}
const pictureInput=document.querySelector("[name=picture]");
if(pictureInput){
    const preview=byId("photoPreview"), original=preview.firstElementChild;
    let url;
    pictureInput.onchange=()=>{
        if(url) URL.revokeObjectURL(url);
        preview.replaceChildren(original);
        const file=pictureInput.files[0];
        byId("pictureName").textContent=file?.name||t("Görsel seçin");
        pictureInput.setCustomValidity("");
        if(!file) return;
        if(file.size>5242880 || !["image/jpeg","image/png","image/webp"].includes(file.type)){
            pictureInput.setCustomValidity(t("En fazla 5 MB büyüklüğünde bir JPEG, PNG veya WebP seçin."));
            pictureInput.reportValidity();
            return;
        }
        const img=new Image();
        img.className="photo uploaded";
        img.alt=t("Seçilen fotoğraf");
        img.onerror=()=>{pictureInput.setCustomValidity(t("Görsel okunamadı."));pictureInput.reportValidity()};
        img.src=url=URL.createObjectURL(file);
        preview.replaceChildren(img);
    };
}
const requests=byId("requests");
if(requests){
    const search=requests.querySelector("input"), rows=all(".request-row");
    search.oninput=()=>{
        for(const row of rows) row.hidden=!row.textContent.toLocaleLowerCase("tr").includes(search.value.toLocaleLowerCase("tr").trim());
        requests.querySelector("p").hidden=rows.some(row=>!row.hidden);
    };
    function lockModel(){
        const number=byId("Input_OrderNumber").value;
        const request=rows.find(row=>row.dataset.number===number);
        const product=byId("Input_ProductModelId");
        for(const opt of product.options) opt.disabled=!!request && opt.value!==request.dataset.model;
    }
    lockModel();
    for(const row of rows) row.onclick=()=>{
        const r=row.dataset;
        byId("selected-number").textContent=r.number;
        const start=byId("Input_StartOn");
        for(const [id,value] of Object.entries({OrderNumber:r.number,CustomerName:r.site,ProductModelId:r.model,
            PlannedQuantity:r.quantity,ReceivedOn:r.date,DueOn:r.due,StartOn:start.value>=r.date && start.value<=r.due?start.value:r.date})){
            const field=byId("Input_"+id);
            field.value=value;
            field.dispatchEvent(new Event("change"));
        }
        requests.close();
        lockModel();

    };
}
