from pathlib import Path
import csv, io, time
import requests
from PIL import Image, ImageOps
from ddgs import DDGS

ROOT = Path(__file__).resolve().parent
OUT = ROOT / "Content" / "Images"
OUT.mkdir(parents=True, exist_ok=True)
ROWS = [('THUOC001', 'Paracetamol 500mg', 'paracetamol.png', ''), ('THUOC002', 'Amoxicillin 500mg', 'amoxicillin-mekophar.png', ''), ('THUOC003', 'Vitamin C 500mg', 'vitamin-c-khapharco.png', ''), ('THUOC004', 'Cetirizine 10mg', 'cetirizin-imexpharm.png', ''), ('THUOC005', 'Omeprazole 20mg', 'omeprazole-brawn.png', ''), ('THUOC006', 'Nước muối sinh lý 0,9%', 'nuoc-muoi-vinh-phuc.png', ''), ('THUOC101', 'Oresol 245 DHG', 'THUOC101.jpg', 'https://thuocsuckhoe.com.vn/images/2020/05/15/p00219-1-l.jpg'), ('THUOC102', 'Smecta 3g', 'THUOC102.jpg', 'https://cdn.tgdd.vn/Products/Images/10042/318541/bot-pha-hon-dich-uong-smecta-3g-tri-cac-trieu-chung-tieu-chay-cap-1-1.jpg'), ('THUOC103', 'Clanoz 10mg', 'THUOC103.jpg', 'https://cdn.nhathuoclongchau.com.vn/v1/static/DSC_07342_402b330a96.jpg'), ('THUOC104', 'Ibuprofen 200mg', 'THUOC104.jpg', 'https://cdn-web-cache-img.thuocsi.vn/img/img-proxy.thuocsi.vn/thuocsi-live/images/2022706e2bb081fd117facf47cde06e1'), ('THUOC105', 'Naproxen 250mg', 'THUOC105.jpg', ''), ('THUOC106', 'Diclofenac 50mg', 'THUOC106.jpg', 'https://bizweb.dktcdn.net/thumb/1024x1024/100/404/633/products/diclo-50.jpg?v=1682156849030'), ('THUOC107', 'Paracetamol 250mg', 'THUOC107.jpg', 'https://cdn.hstatic.net/products/200000142961/z6945743706762_487171925199598b4e38c1dd0dffe4f0_52b7a891b0ab476d995cda25259f4d3b_master.jpg'), ('THUOC108', 'Paracetamol 650mg', 'THUOC108.jpg', 'https://duocgiasi.com/image/6037c6799402e33868c317bb/thumbnailfix.jpg'), ('THUOC109', 'Cefalexin 500mg', 'THUOC109.jpg', 'https://api.giathuoctot.com/filestorage/filestorage/get-image?token=NittN25qZFRNTjJQL1gzVWk4WS9HRUxxY0VlQkJGWXhvUlg1b0lHVzErM2pXL2JSQ3hRK3Q2Q0Ywcnk5WHJRUw'), ('THUOC110', 'Cefuroxim 250mg', 'THUOC110.jpg', 'https://ql.thuocchuan.vn/storage/app/sanpham/4929907_15-30-26-16102025.jpg'), ('THUOC111', 'Azithromycin 250mg', 'THUOC111.jpg', 'https://cdnv2.tgdd.vn/mwg-static/ankhang/Products/Images/10026/157513/azithromycin-250mg-thumb-638676296471413260-600x600.jpg'), ('THUOC112', 'Doxycyclin 100mg', 'THUOC112.jpg', 'https://bizweb.dktcdn.net/thumb/large/100/504/772/products/doxycyclin-100-vi.jpg?v=1722570848997'), ('THUOC113', 'Pantoprazol 40mg', 'THUOC113.jpg', 'https://duocdienvietnam.com/wp-content/uploads/filemanager/data-images/2022/5/09/thuoc_pantoprazol_40mg_domesco.jpg'), ('THUOC114', 'Esomeprazol 20mg', 'THUOC114.jpg', ''), ('THUOC115', 'Lactulose 10g/15ml', 'THUOC115.webp', 'https://cdn.famitaa.net/storage/uploads/noidung/pharmedic-lactulose-10g-hop-10-goi-15ml-0.webp'), ('THUOC116', 'Simethicone 80mg', 'THUOC116.jpg', ''), ('THUOC117', 'Racecadotril 100mg', 'THUOC117.jpg', ''), ('THUOC118', 'Acetylcystein 200mg', 'THUOC118.jpg', ''), ('THUOC119', 'Bromhexin 8mg', 'THUOC119.jpg', ''), ('THUOC120', 'Ambroxol 30mg', 'THUOC120.jpg', ''), ('THUOC121', 'Dextromethorphan 15mg', 'THUOC121.jpg', ''), ('THUOC122', 'Guaifenesin 100mg', 'THUOC122.jpg', ''), ('THUOC123', 'Fexofenadin 120mg', 'THUOC123.jpg', ''), ('THUOC124', 'Desloratadin 5mg', 'THUOC124.jpg', ''), ('THUOC125', 'Clorpheniramin 4mg', 'THUOC125.jpg', ''), ('THUOC126', 'Vitamin B1 100mg', 'THUOC126.jpg', ''), ('THUOC127', 'Vitamin B6 50mg', 'THUOC127.jpg', ''), ('THUOC128', 'Vitamin B12 500mcg', 'THUOC128.jpg', ''), ('THUOC129', 'Vitamin D3 400IU', 'THUOC129.jpg', ''), ('THUOC130', 'Calci carbonat 500mg', 'THUOC130.jpg', ''), ('THUOC131', 'Povidon iod 10%', 'THUOC131.jpg', ''), ('THUOC132', 'Natri clorid 0,9% 10ml', 'THUOC132.jpg', ''), ('THUOC133', 'Kẽm oxyd 10%', 'THUOC133.jpg', ''), ('THUOC134', 'Clotrimazol 1%', 'THUOC134.jpg', '')]

def save_image(url, dest):
    with requests.get(url, timeout=(8,15), stream=True, headers={"User-Agent":"Mozilla/5.0"}) as r:
        r.raise_for_status()
        buf = bytearray()
        for chunk in r.iter_content(65536):
            buf.extend(chunk)
            if len(buf)>12*1024*1024: raise ValueError("Image too large")
    with Image.open(io.BytesIO(buf)) as im:
        if min(im.size)<180: raise ValueError("Image too small")
        im = ImageOps.exif_transpose(im).convert("RGBA")
        bg = Image.new("RGB", im.size, "white")
        bg.paste(im, mask=im.getchannel("A"))
        bg.thumbnail((1000,1000))
        bg.save(dest, quality=90)

def valid(path):
    try:
        with Image.open(path) as im: im.verify()
        return True
    except Exception: return False

log=[]
for code,name,file,url in ROWS:
    dest=OUT/file
    print(code, name, flush=True)
    if valid(dest):
        log.append((code,name,file,"Existing - review","")); continue
    candidates=[url] if url else []
    try:
        candidates += [r.get("image", "") for r in DDGS().images(name+" hop thuoc bao bi", max_results=6)]
    except Exception as e: print("Search:",e)
    ok=False
    for link in dict.fromkeys(candidates):
        if not link.startswith(("https://","http://")): continue
        try:
            save_image(link,dest)
            log.append((code,name,file,"Downloaded - REVIEW REQUIRED",link)); ok=True; break
        except Exception as e: print("  Skip:",str(e)[:120])
    if not ok: log.append((code,name,file,"Missing",""))
    time.sleep(1)
with (ROOT/"KetQuaTaiAnh.csv").open("w",encoding="utf-8-sig",newline="") as f:
    w=csv.writer(f); w.writerow(["MaThuoc","TenThuoc","File","TrangThai","Nguon"]); w.writerows(log)
print("Images available:",sum(r[3]!="Missing" for r in log),"/",len(ROWS))
print("Check packaging, strength and manufacturer before using images.")
