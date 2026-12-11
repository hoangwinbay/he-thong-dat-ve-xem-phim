# -*- coding: utf-8 -*-
import json
import os
import sys
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

WORKSPACE_DIR = r"d:\He_Thong_Dat_Ve_Xem_Phim"
IMG_DIR = os.path.join(WORKSPACE_DIR, "report_images")
OUTPUT_DOCX = os.path.join(WORKSPACE_DIR, "BaoCao_HeThong_DatVeXemPhim_SOA_gRPC_DayDu.docx")


# ==============================================================================
# DOCX STYLING & FORMATTING HELPERS (VIETNAMESE ACADEMIC STANDARD)
# ==============================================================================

def set_cell_shading(cell, color_hex):
    shading = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{color_hex}"/>')
    cell._tc.get_or_add_tcPr().append(shading)


def set_cell_margins(cell, top=90, bottom=90, left=130, right=130):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for m, val in [('top', top), ('bottom', bottom), ('left', left), ('right', right)]:
        node = OxmlElement(f'w:{m}')
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)


def set_table_borders(table, border_color="CBD5E1"):
    tblPr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="6" w:space="0" w:color="{border_color}"/>'
        f'<w:bottom w:val="single" w:sz="8" w:space="0" w:color="1E3A8A"/>'
        f'<w:left w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:insideH w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'<w:insideV w:val="single" w:sz="4" w:space="0" w:color="{border_color}"/>'
        f'</w:tblBorders>'
    )
    tblPr.append(borders)


def set_row_cant_split(row):
    trPr = row._tr.get_or_add_trPr()
    trPr.append(OxmlElement('w:cantSplit'))


def set_repeat_table_header(row):
    trPr = row._tr.get_or_add_trPr()
    trPr.append(OxmlElement('w:tblHeader'))


def configure_document():
    doc = Document()
    for section in doc.sections:
        section.page_width = Inches(8.27)   # A4 width
        section.page_height = Inches(11.69) # A4 height
        section.top_margin = Inches(0.85)
        section.bottom_margin = Inches(0.85)
        section.left_margin = Inches(1.05)
        section.right_margin = Inches(0.80)

        # Header & Footer
        section.different_first_page_header_footer = True
        hdr = section.header
        hp = hdr.paragraphs[0]
        hp.alignment = WD_ALIGN_PARAGRAPH.RIGHT
        hrun = hp.add_run("Báo cáo Kiến trúc Hướng Dịch vụ Đa ngôn ngữ & gRPC (Polyglot SOA + gRPC HTTP/2) — Rạp CineGo")
        hrun.font.name = "Times New Roman"
        hrun.font.size = Pt(9.5)
        hrun.font.italic = True
        hrun.font.color.rgb = RGBColor(100, 116, 139)

        ftr = section.footer
        fp = ftr.paragraphs[0]
        fp.alignment = WD_ALIGN_PARAGRAPH.CENTER
        frun = fp.add_run("Rạp Chiếu Phim CineGo — C# (.NET 8) • Python (FastAPI) • Node.js (Express) • gRPC (HTTP/2 + Protobuf) • Docker")
        frun.font.name = "Times New Roman"
        frun.font.size = Pt(9.5)
        frun.font.color.rgb = RGBColor(100, 116, 139)

    normal = doc.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(12.5)
    normal.font.color.rgb = RGBColor(15, 23, 42)
    normal._element.rPr.rFonts.set(qn('w:eastAsia'), 'Times New Roman')
    normal.paragraph_format.line_spacing = 1.28
    normal.paragraph_format.space_after = Pt(5)
    return doc


def add_chapter_title(doc, chap_label, title_text):
    doc.add_page_break()
    p_lbl = doc.add_paragraph()
    p_lbl.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_lbl.paragraph_format.space_before = Pt(6)
    p_lbl.paragraph_format.space_after = Pt(2)
    r_lbl = p_lbl.add_run(chap_label.upper())
    r_lbl.font.name = "Times New Roman"
    r_lbl.font.size = Pt(14)
    r_lbl.font.bold = True
    r_lbl.font.color.rgb = RGBColor(30, 64, 175)

    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(14)
    r = p.add_run(title_text.upper())
    r.font.name = "Times New Roman"
    r.font.size = Pt(17)
    r.font.bold = True
    r.font.color.rgb = RGBColor(15, 23, 42)

    pPr = p._p.get_or_add_pPr()
    pBdr = parse_xml(
        f'<w:pBdr {nsdecls("w")}>'
        f'<w:bottom w:val="single" w:sz="12" w:space="6" w:color="1E40AF"/>'
        f'</w:pBdr>'
    )
    pPr.append(pBdr)


def add_h1(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(13)
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(14)
    r.font.bold = True
    r.font.color.rgb = RGBColor(30, 58, 138)


def add_h2(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(9)
    p.paragraph_format.space_after = Pt(4)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(13)
    r.font.bold = True
    r.font.color.rgb = RGBColor(15, 118, 110)


def add_h3(doc, text):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(7)
    p.paragraph_format.space_after = Pt(3)
    p.paragraph_format.keep_with_next = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12.5)
    r.font.bold = True
    r.font.italic = True
    r.font.color.rgb = RGBColor(51, 65, 85)


def add_para(doc, text, bold_prefix=None, indent=True):
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    if indent and not bold_prefix:
        p.paragraph_format.first_line_indent = Inches(0.28)
    p.paragraph_format.space_after = Pt(5)
    p.paragraph_format.line_spacing = 1.28
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(12.5)
        rb.font.bold = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12.5)
    return p


def add_bullet(doc, bold_prefix, text):
    p = doc.add_paragraph(style="List Bullet")
    p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
    p.paragraph_format.space_after = Pt(3.5)
    p.paragraph_format.line_spacing = 1.24
    if bold_prefix:
        rb = p.add_run(bold_prefix)
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(12.5)
        rb.font.bold = True
    r = p.add_run(text)
    r.font.name = "Times New Roman"
    r.font.size = Pt(12.5)
    return p


def add_reference_box(doc, title, ref_items):
    """Khung trích dẫn nguồn lý thuyết chính thống có xác thực ngay bên dưới mục lý thuyết."""
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    set_cell_shading(cell, "F1F5F9")
    set_cell_margins(cell, top=100, bottom=100, left=160, right=140)
    tcPr = cell._tc.get_or_add_tcPr()
    borders = parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:left w:val="single" w:sz="24" w:space="0" w:color="1E40AF"/>'
        f'<w:top w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        f'<w:right w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        f'<w:bottom w:val="single" w:sz="4" w:space="0" w:color="CBD5E1"/>'
        f'</w:tcBorders>'
    )
    tcPr.append(borders)

    p0 = cell.paragraphs[0]
    p0.paragraph_format.space_before = Pt(0)
    p0.paragraph_format.space_after = Pt(3)
    rt = p0.add_run(f"Nguồn tham khảo chính thống & Xác thực — {title}:")
    rt.font.name = "Times New Roman"
    rt.font.size = Pt(11)
    rt.font.bold = True
    rt.font.color.rgb = RGBColor(30, 64, 175)

    for item in ref_items:
        pi = cell.add_paragraph()
        pi.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        pi.paragraph_format.space_before = Pt(1)
        pi.paragraph_format.space_after = Pt(2)
        pi.paragraph_format.line_spacing = 1.18
        ri = pi.add_run(f"• {item}")
        ri.font.name = "Times New Roman"
        ri.font.size = Pt(10.5)
        ri.font.italic = True
        ri.font.color.rgb = RGBColor(51, 65, 85)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_before = Pt(0)
    sp.paragraph_format.space_after = Pt(4)


def add_code_block(doc, title, code_text):
    p_lbl = doc.add_paragraph()
    p_lbl.paragraph_format.space_before = Pt(6)
    p_lbl.paragraph_format.space_after = Pt(2)
    p_lbl.paragraph_format.keep_with_next = True
    rl = p_lbl.add_run(title)
    rl.font.name = "Times New Roman"
    rl.font.size = Pt(11)
    rl.font.bold = True
    rl.font.color.rgb = RGBColor(30, 58, 138)

    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    cell = tbl.cell(0, 0)
    set_cell_shading(cell, "0F172A")
    set_cell_margins(cell, top=100, bottom=100, left=140, right=140)
    p = cell.paragraphs[0]
    p.paragraph_format.space_before = Pt(0)
    p.paragraph_format.space_after = Pt(0)
    p.paragraph_format.line_spacing = 1.12
    rc = p.add_run(code_text.strip("\n"))
    rc.font.name = "Consolas"
    rc.font.size = Pt(9.2)
    rc.font.color.rgb = RGBColor(241, 245, 249)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_after = Pt(4)


def add_styled_table(doc, headers, rows, col_widths=None, caption=None):
    if caption:
        pc = doc.add_paragraph()
        pc.alignment = WD_ALIGN_PARAGRAPH.CENTER
        pc.paragraph_format.space_before = Pt(8)
        pc.paragraph_format.space_after = Pt(3)
        pc.paragraph_format.keep_with_next = True
        rc = pc.add_run(caption)
        rc.font.name = "Times New Roman"
        rc.font.size = Pt(11.5)
        rc.font.bold = True
        rc.font.italic = True
        rc.font.color.rgb = RGBColor(30, 58, 138)

    tbl = doc.add_table(rows=len(rows) + 1, cols=len(headers))
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(tbl)

    # Header row
    hdr_row = tbl.rows[0]
    set_repeat_table_header(hdr_row)
    set_row_cant_split(hdr_row)
    for j, h_text in enumerate(headers):
        cell = hdr_row.cells[j]
        set_cell_shading(cell, "1E3A8A")
        set_cell_margins(cell, top=95, bottom=95, left=100, right=100)
        cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
        p = cell.paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER
        p.paragraph_format.space_before = Pt(0)
        p.paragraph_format.space_after = Pt(0)
        r = p.add_run(h_text)
        r.font.name = "Times New Roman"
        r.font.size = Pt(10.8)
        r.font.bold = True
        r.font.color.rgb = RGBColor(255, 255, 255)

    # Data rows
    for i, row_data in enumerate(rows):
        row = tbl.rows[i + 1]
        set_row_cant_split(row)
        bg = "FFFFFF" if i % 2 == 0 else "F8FAFC"
        for j, val in enumerate(row_data):
            cell = row.cells[j]
            set_cell_shading(cell, bg)
            set_cell_margins(cell, top=75, bottom=75, left=95, right=95)
            cell.vertical_alignment = WD_ALIGN_VERTICAL.CENTER
            p = cell.paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.LEFT
            p.paragraph_format.space_before = Pt(0)
            p.paragraph_format.space_after = Pt(0)
            p.paragraph_format.line_spacing = 1.15
            r = p.add_run(str(val))
            r.font.name = "Times New Roman"
            r.font.size = Pt(10.5)
            if j == 0:
                r.font.bold = True

    if col_widths:
        for row in tbl.rows:
            for j, w in enumerate(col_widths):
                row.cells[j].width = Inches(w)

    sp = doc.add_paragraph()
    sp.paragraph_format.space_after = Pt(5)
    return tbl


def add_figure(doc, filename, caption, width_inches=6.3):
    img_path = os.path.join(IMG_DIR, filename)
    if not os.path.exists(img_path):
        add_para(doc, f"[Thiếu tệp hình ảnh: {img_path}]", indent=False)
        return
    p_img = doc.add_paragraph()
    p_img.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_img.paragraph_format.space_before = Pt(8)
    p_img.paragraph_format.space_after = Pt(3)
    p_img.paragraph_format.keep_with_next = True
    run_img = p_img.add_run()
    run_img.add_picture(img_path, width=Inches(width_inches))

    p_cap = doc.add_paragraph()
    p_cap.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_cap.paragraph_format.space_before = Pt(0)
    p_cap.paragraph_format.space_after = Pt(9)
    rc = p_cap.add_run(caption)
    rc.font.name = "Times New Roman"
    rc.font.size = Pt(11.5)
    rc.font.italic = True
    rc.font.bold = True
    rc.font.color.rgb = RGBColor(51, 65, 85)


# ==============================================================================
# COVER PAGE & TABLE OF CONTENTS OVERVIEW
# ==============================================================================

def build_cover_and_toc(doc):
    p_top = doc.add_paragraph()
    p_top.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_top.paragraph_format.space_before = Pt(16)
    p_top.paragraph_format.space_after = Pt(4)
    r1 = p_top.add_run("BÁO CÁO ĐỒ ÁN PHÁT TRIỂN PHẦN MỀM HƯỚNG DỊCH VỤ\nKIẾN TRÚC HƯỚNG DỊCH VỤ ĐA NGÔN NGỮ (POLYGLOT SOA)")
    r1.font.name = "Times New Roman"
    r1.font.size = Pt(13.5)
    r1.font.bold = True
    r1.font.color.rgb = RGBColor(30, 58, 138)

    p_line = doc.add_paragraph()
    p_line.alignment = WD_ALIGN_PARAGRAPH.CENTER
    rl = p_line.add_run("──────────────────── ❖ ────────────────────")
    rl.font.name = "Times New Roman"
    rl.font.size = Pt(12)
    rl.font.color.rgb = RGBColor(100, 116, 139)

    p_sub = doc.add_paragraph()
    p_sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_sub.paragraph_format.space_before = Pt(42)
    p_sub.paragraph_format.space_after = Pt(8)
    rs = p_sub.add_run("ĐỀ TÀI NGHIÊN CỨU & XÂY DỰNG HỆ THỐNG:")
    rs.font.name = "Times New Roman"
    rs.font.size = Pt(13)
    rs.font.bold = True
    rs.font.color.rgb = RGBColor(71, 85, 105)

    p_title = doc.add_paragraph()
    p_title.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_title.paragraph_format.space_before = Pt(6)
    p_title.paragraph_format.space_after = Pt(14)
    rt = p_title.add_run("PHÂN TÍCH, THIẾT KẾ VÀ XÂY DỰNG\nHỆ THỐNG ĐẶT VÉ XEM PHIM TRỰC TUYẾN RẠP CINEGO\nTHEO KIẾN TRÚC HƯỚNG DỊCH VỤ ĐA NGÔN NGỮ\nKẾT HỢP GIAO TIẾP gRPC (HTTP/2 + PROTOBUF) & DOCKER")
    rt.font.name = "Times New Roman"
    rt.font.size = Pt(19.5)
    rt.font.bold = True
    rt.font.color.rgb = RGBColor(15, 23, 42)

    # Highlight box on cover
    tbl = doc.add_table(rows=1, cols=1)
    tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
    c = tbl.cell(0, 0)
    set_cell_shading(c, "EFF6FF")
    set_cell_margins(c, top=140, bottom=140, left=200, right=200)
    tcPr = c._tc.get_or_add_tcPr()
    tcPr.append(parse_xml(
        f'<w:tcBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="10" w:space="0" w:color="1E40AF"/>'
        f'<w:bottom w:val="single" w:sz="10" w:space="0" w:color="1E40AF"/>'
        f'<w:left w:val="single" w:sz="10" w:space="0" w:color="1E40AF"/>'
        f'<w:right w:val="single" w:sz="10" w:space="0" w:color="1E40AF"/>'
        f'</w:tcBorders>'
    ))
    specs = [
        ("Mô hình kiến trúc:", "Kiến trúc Hướng Dịch vụ Đa ngôn ngữ 4 tầng (4-Tier Polyglot SOA + gRPC)"),
        ("Nền tảng đa ngôn ngữ:", "C# (ASP.NET Core 8 + Grpc.AspNetCore) • Python (FastAPI + grpc.aio) • Node.js (Express + @grpc/grpc-js)"),
        ("Giao tiếp liên dịch vụ:", "gRPC trên HTTP/2 + Protocol Buffers (.proto) cả chiều Bắc–Nam (Gateway) và Đông–Tây (Service-to-Service)"),
        ("Cơ sở dữ liệu:", "Microsoft SQL Server 2022 — CSDL_DatVeXemPhim (14 bảng chuẩn hóa 3NF/BCNF)"),
        ("Cơ chế bảo mật:", "PBKDF2-HMAC-SHA256 (100.000 vòng, Salt 16B) • Chống IDOR vé cá nhân • RBAC Quản trị"),
        ("Đóng gói triển khai:", "Docker & Docker Compose (11 Containers tự động khởi tạo CSDL & kết nối mạng nội bộ)"),
    ]
    for idx, (k, v) in enumerate(specs):
        p = c.paragraphs[0] if idx == 0 else c.add_paragraph()
        p.paragraph_format.space_before = Pt(2)
        p.paragraph_format.space_after = Pt(3)
        rk = p.add_run(f"▪ {k} ")
        rk.font.name = "Times New Roman"
        rk.font.size = Pt(11.5)
        rk.font.bold = True
        rk.font.color.rgb = RGBColor(30, 58, 138)
        rv = p.add_run(v)
        rv.font.name = "Times New Roman"
        rv.font.size = Pt(11.5)

    p_year = doc.add_paragraph()
    p_year.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p_year.paragraph_format.space_before = Pt(65)
    ry = p_year.add_run("NĂM 2026")
    ry.font.name = "Times New Roman"
    ry.font.size = Pt(13)
    ry.font.bold = True
    ry.font.color.rgb = RGBColor(30, 58, 138)

    # TOC Overview Page
    doc.add_page_break()
    add_h1(doc, "CẤU TRÚC TỔNG QUAN BÁO CÁO")
    add_para(doc, "Báo cáo đồ án được trình bày thành 03 chương chính theo chuẩn tài liệu kỹ thuật phần mềm và học thuật, trong đó mọi khái niệm lý thuyết, quyết định lựa chọn ngôn ngữ lập trình và giao thức giao tiếp liên dịch vụ đều được đối chiếu với các chuẩn quốc tế và tài liệu chính thống có xác thực (OASIS, Thomas Erl, Roy Fielding, Microsoft .NET Architecture Guide, NIST, IETF RFC, OWASP, Codd/Silberschatz và Docker Inc.):")

    toc_rows = [
        ["CHƯƠNG 1", "MÔ TẢ BÀI TOÁN",
         "1.1. Đặt vấn đề, bối cảnh thực tiễn tại Rạp CineGo và cơ sở lý thuyết SOA (OASIS, Thomas Erl)\n"
         "1.2. Mục tiêu và phạm vi của hệ thống sau tái cấu trúc & chuẩn hóa\n"
         "1.3. Phân tích các tác nhân (Actors) và ma trận phân quyền nghiệp vụ\n"
         "1.4. Quy trình nghiệp vụ cốt lõi (Business Process Workflow — Hình 1.1)\n"
         "1.5. Đặc tả yêu cầu chức năng và yêu cầu phi chức năng"],
        ["CHƯƠNG 2", "PHÂN TÍCH VÀ THIẾT KẾ HỆ THỐNG",
         "2.1. Thiết kế kiến trúc tổng thể hệ thống Polyglot SOA 4 tầng kết hợp gRPC (Hình 2.1)\n"
         "2.2. Ngôn ngữ lập trình của từng dịch vụ, lý do lựa chọn công nghệ và nguồn tham khảo xác thực\n"
         "2.3. Cơ chế giao tiếp gRPC (HTTP/2 + Protocol Buffers): Chuyển đổi REST-to-gRPC tại Gateway & Gọi gRPC Liên dịch vụ Đông–Tây (Hình 2.2)\n"
         "2.4. Mô tả đầy đủ chức năng, phạm vi dữ liệu và hợp đồng gRPC của từng dịch vụ (9 thành phần)\n"
         "2.5. Phân tích Use Case hệ thống và phân quyền RBAC (Hình 2.3)\n"
         "2.6. Thiết kế Hợp đồng Dịch vụ SOA & Hợp đồng nhị phân Protocol Buffers .proto (Hình 2.4)\n"
         "2.7. Thiết kế Biểu đồ Tuần tự giao tiếp gRPC đa ngôn ngữ & RBAC/Soát vé QR (Hình 2.5 & Hình 2.6)\n"
         "2.8. Thiết kế Cơ sở dữ liệu chuẩn hóa 3NF/BCNF 14 bảng & loại bỏ dư thừa RapChieu (Hình 2.7)\n"
         "2.9. Thiết kế Bảo mật: Mã băm PBKDF2-HMAC-SHA256, Cô lập vé chống IDOR & RBAC Quản trị"],
        ["CHƯƠNG 3", "CÀI ĐẶT VÀ KIỂM THỬ HỆ THỐNG",
         "3.1. Môi trường cài đặt, công nghệ gRPC đa ngôn ngữ và cấu trúc thư mục dự án\n"
         "3.2. Cài đặt mã nguồn thực tế Hợp đồng .proto, gRPC Server & gRPC Client trên C#, Python và Node.js\n"
         "3.3. Đóng gói và triển khai Container hóa với Docker & Docker Compose 11 Containers (Hình 3.1)\n"
         "3.4. Kiểm thử hệ thống (gRPC Health Check, REST-to-gRPC, Chuỗi gRPC Liên dịch vụ, Bảo mật IDOR/RBAC)\n"
         "3.5. Đánh giá kết quả đạt được và hướng phát triển"],
        ["PHỤ LỤC", "TÀI LIỆU THAM KHẢO CHÍNH THỐNG",
         "Danh mục 16 tài liệu chuẩn quốc tế (OASIS, IETF RFC 9113 HTTP/2, Google/CNCF gRPC, Protobuf v3, NIST, OWASP, Microsoft, Codd) chuẩn IEEE."]
    ]
    add_styled_table(doc, ["Phần / Chương", "Tên Chương", "Nội dung chi tiết"], toc_rows,
                     col_widths=[1.15, 1.75, 3.5], caption="Bảng 0.1. Đề cương chi tiết cấu trúc 3 chương của báo cáo")

    fig_rows = [
        ["Hình 1.1", "Sơ đồ quy trình nghiệp vụ đặt vé trực tuyến, thanh toán và soát vé QR tại Rạp CineGo", "Chương 1 (Mục 1.4)"],
        ["Hình 2.1", "Sơ đồ kiến trúc tổng thể hệ thống CineGo theo mô hình Polyglot SOA 4 tầng kết hợp gRPC HTTP/2", "Chương 2 (Mục 2.1)"],
        ["Hình 2.2", "Sơ đồ cơ chế giao tiếp gRPC đa ngôn ngữ: Chuyển đổi REST-to-gRPC Bắc–Nam & Gọi trực tiếp Đông–Tây", "Chương 2 (Mục 2.3)"],
        ["Hình 2.3", "Sơ đồ phân rã Use Case tổng quát và phân quyền tác nhân RBAC của hệ thống CineGo", "Chương 2 (Mục 2.5)"],
        ["Hình 2.4", "Sơ đồ Hợp đồng Dịch vụ SOA & Bộ 04 Hợp đồng nhị phân Protocol Buffers (.proto)", "Chương 2 (Mục 2.6)"],
        ["Hình 2.5", "Biểu đồ tuần tự giao tiếp gRPC đa ngôn ngữ (C# ↔ Python ↔ Node.js) trong luồng Đặt vé & Thanh toán", "Chương 2 (Mục 2.7.1)"],
        ["Hình 2.6", "Biểu đồ tuần tự luồng xác thực RBAC Quản trị, thu tiền tại quầy và soát vé QR check-in", "Chương 2 (Mục 2.7.2)"],
        ["Hình 2.7", "Sơ đồ quan hệ thực thể (ERD) 14 bảng chuẩn hóa 3NF/BCNF của CSDL_DatVeXemPhim", "Chương 2 (Mục 2.8)"],
        ["Hình 2.8", "Sơ đồ phối hợp 4 dịch vụ gRPC & Tái sử dụng dịch vụ dùng chung giữa 2 quy trình nghiệp vụ", "Chương 2 (Mục 2.4.9)"],
        ["Hình 3.1", "Sơ đồ kiến trúc triển khai Container hóa hệ thống CineGo với Docker Compose (11 Containers)", "Chương 3 (Mục 3.3)"],
    ]
    add_styled_table(doc, ["Số hiệu", "Tên sơ đồ / Biểu đồ kỹ thuật", "Vị trí"], fig_rows,
                     col_widths=[0.95, 4.15, 1.3], caption="Bảng 0.2. Danh mục các sơ đồ kiến trúc và biểu đồ thiết kế trong báo cáo")


# -*- coding: utf-8 -*-

# ==============================================================================
# CHƯƠNG 1: MÔ TẢ BÀI TOÁN
# ==============================================================================

def build_chapter_1(doc):
    add_chapter_title(doc, "Chương 1", "Mô Tả Bài Toán")

    # 1.1
    add_h1(doc, "1.1. Đặt vấn đề, bối cảnh thực tiễn và cơ sở lý thuyết Kiến trúc Hướng Dịch vụ (SOA)")
    add_para(doc, "Trong bối cảnh chuyển đổi số ngành công nghiệp giải trí và điện ảnh, hoạt động bán vé tại các rạp chiếu phim hiện đại đòi hỏi khả năng phục vụ tức thời trên đa kênh (trực tuyến qua trình duyệt web và bán vé/thu ngân trực tiếp tại quầy), đồng thời phải đảm bảo tính chính xác tuyệt đối về trạng thái ghế ngồi theo từng suất chiếu. Tại một tổ hợp rạp chiếu phim tiêu chuẩn hoạt động độc lập như Rạp Chiếu Phim CineGo (quy mô 05 phòng chiếu chuyên biệt: Phòng Standard 2D, Phòng IMAX Laser, Phòng Gold Class VIP và Phòng Couple Sweetbox với tổng cộng 152 ghế định danh), bài toán đặt ra không chỉ dừng lại ở việc hiển thị thông tin phim mà là sự phối hợp nhịp nhàng giữa 06 miền nghiệp vụ khác nhau: Quản lý định danh & bảo mật người dùng, Quản lý danh mục phim & đánh giá khán giả, Lập lịch suất chiếu & kiểm soát trạng thái sơ đồ ghế theo thời gian thực, Xử lý đơn đặt vé & phát hành vé điện tử QR, Xử lý giao dịch thanh toán nguyên tử và Phát hành thông báo hộp thư.")

    add_para(doc, "Nếu tiếp cận theo lối kiến trúc nguyên khối truyền thống (Monolithic Architecture) — nơi giao diện khách hàng, giao diện quản trị, logic giữ ghế, xử lý thanh toán và truy xuất cơ sở dữ liệu bị đóng gói cứng vào cùng một tiến trình thực thi duy nhất — hệ thống sẽ bộc lộ nhiều hạn chế nghiêm trọng trong vận hành thực tế:")
    add_bullet(doc, "Sự phụ thuộc chặt về mặt công nghệ (Technology Lock-in): ",
               "Toàn bộ hệ thống bị ép buộc viết bằng một ngôn ngữ lập trình duy nhất, không thể tận dụng thế mạnh riêng biệt của từng hệ sinh thái công nghệ cho từng loại tải công việc (ví dụ: độ an toàn kiểu tĩnh và mật mã học chuẩn doanh nghiệp của C# .NET cho định danh/đặt vé; tốc độ xử lý truy vấn dữ liệu danh mục gọn nhẹ của Python FastAPI; hay mô hình Event-Loop bất đồng bộ non-blocking I/O của Node.js cho thanh toán và thông báo).")
    add_bullet(doc, "Khó bảo trì, mở rộng và cô lập lỗi: ",
               "Một thay đổi nhỏ ở mô-đun đánh giá phim hoặc thông báo cũng buộc phải biên dịch và khởi động lại toàn bộ tiến trình đặt vé và thanh toán đang phục vụ khách hàng.")
    add_bullet(doc, "Dư thừa dữ liệu khi thiết kế thiếu chuẩn hóa theo phạm vi bài toán thực: ",
               "Nhiều hệ thống sao chép máy móc mô hình chuỗi đa cụm rạp (lưu thêm bảng Rạp chiếu và khóa ngoại Mã rạp ở mọi phòng chiếu, đồng thời tách riêng một dịch vụ Quản lý Rạp chỉ để trả về đúng 01 bản ghi cố định) làm phát sinh độ trễ gọi mạng không cần thiết và gây dư thừa cấu trúc dữ liệu.")

    add_para(doc, "Để giải quyết triệt để các bất cập trên, đề tài áp dụng mô hình Kiến trúc Hướng Dịch vụ (Service-Oriented Architecture — SOA) kết hợp lập trình đa ngôn ngữ (Polyglot Programming). Theo Mô hình Tham chiếu Chuẩn Quốc tế OASIS SOA-RM v1.0 [1], Kiến trúc Hướng Dịch vụ (SOA) được định nghĩa chính thức là một mô hình tổ chức và khai thác các năng lực phân tán (distributed capabilities) có thể nằm dưới quyền quản trị của các miền nghiệp vụ khác nhau, cung cấp phương thức chuẩn hóa để các thực thể tiêu thụ dịch vụ (Service Consumers) tương tác với các thực thể cung cấp dịch vụ (Service Providers) thông qua các Hợp đồng Dịch vụ (Service Contracts) tường minh.")

    add_para(doc, "Bên cạnh mô hình chuẩn OASIS, Thomas Erl [2] đã hệ thống hóa 08 nguyên lý thiết kế dịch vụ cốt lõi (Service-Orientation Design Principles) làm nền tảng thẩm định một hệ thống SOA chuẩn mực, bao gồm: (1) Hợp đồng dịch vụ chuẩn hóa (Standardized Service Contract), (2) Liên kết lỏng (Service Loose Coupling), (3) Trừu tượng hóa logic nội tại (Service Abstraction), (4) Khả năng tái sử dụng (Service Reusability), (5) Tính tự chủ thực thi (Service Autonomy), (6) Phi trạng thái phiên làm việc (Service Statelessness), (7) Khả năng khám phá và kiểm tra sức khỏe (Service Discoverability) và (8) Khả năng kết hợp điều phối nghiệp vụ (Service Composability). Hệ thống Rạp Chiếu Phim CineGo trong đồ án này được quy hoạch và xây dựng tuân thủ chặt chẽ các nguyên lý trên.")

    add_reference_box(doc, "Cơ sở lý thuyết Kiến trúc Hướng Dịch vụ (SOA)", [
        "[1] OASIS Standard (C. M. MacKenzie, K. Laskey, F. McCabe, P. F. Brown, R. Metz), \"Reference Model for Service Oriented Architecture 1.0 (OASIS SOA-RM)\", Organization for the Advancement of Structured Information Standards, Section 2 & Section 3.1 (Service, Visibility, Interaction, Contract & Policy), 12 Oct 2006. Nguồn xác thực: https://docs.oasis-open.org/soa-rm/v1.0/soa-rm.pdf",
        "[2] Thomas Erl, \"SOA: Principles of Service Design\", Prentice Hall / Pearson Education, ISBN: 978-0132344821, Chapters 6–13 (8 Service-Orientation Principles: Standardized Contract, Loose Coupling, Abstraction, Reusability, Autonomy, Statelessness, Discoverability, Composability), 2007."
    ])

    # 1.2
    add_h1(doc, "1.2. Mục tiêu và phạm vi của hệ thống Rạp Chiếu Phim CineGo")
    add_para(doc, "Đề tài tập trung phân tích, quy hoạch tinh gọn, thiết kế và triển khai hoàn chỉnh hệ thống thông tin phục vụ hoạt động kinh doanh bán vé và vận hành cho tổ hợp duy nhất Rạp Chiếu Phim CineGo với 06 mục tiêu kỹ thuật và nghiệp vụ trọng tâm:")
    add_bullet(doc, "1. Quy hoạch tinh gọn theo đúng phạm vi 01 rạp chiếu phim duy nhất: ",
               "Loại bỏ hoàn toàn bảng dữ liệu dư thừa RapChieu, xóa bỏ khóa ngoại MaRap trên bảng PhongChieu và loại bỏ các dịch vụ vệ tinh phân mảnh không cần thiết (DichVuQuanLyRap, DichVuQuanLyGhe rời, DichVuDanhGiaPhim rời, DichVuQuanLyVeDienTu rời). Các năng lực nghiệp vụ có độ gắn kết cao (High Cohesion) được hợp nhất về đúng 06 dịch vụ nghiệp vụ cốt lõi.")
    add_bullet(doc, "2. Triển khai Kiến trúc Hướng Dịch vụ Đa ngôn ngữ (Polyglot SOA): ",
               "Xây dựng 06 dịch vụ backend độc lập trên 03 nền tảng ngôn ngữ khác nhau phù hợp tối ưu với đặc thù từng miền nghiệp vụ: C# (.NET 8.0 Web API), Python (FastAPI + Uvicorn ASGI) và JavaScript (Node.js + Express.js), được định tuyến và hợp nhất dữ liệu qua một Cổng kết nối duy nhất CongKetNoiAPI (Port 5005).")
    add_bullet(doc, "3. Tách biệt hoàn toàn tầng Giao diện (Service Consumers) và tầng Dịch vụ (Service Providers): ",
               "Hai ứng dụng Web GiaoDienKhachHang (Port 5254) và GiaoDienQuanTri (Port 5074) tuyệt đối không kết nối trực tiếp vào SQL Server mà chỉ giao tiếp qua Cổng API Gateway bằng giao thức chuẩn HTTP/1.1 RESTful JSON.")
    add_bullet(doc, "4. Đảm bảo an toàn mật khẩu và cô lập dữ liệu vé cá nhân (Chống IDOR): ",
               "Triển khai mã băm mật khẩu một chiều có muối PBKDF2-HMAC-SHA256 (100.000 vòng lặp); bắt buộc khách hàng phải đăng nhập mới được chọn ghế, đặt vé và xem lịch sử vé; đồng thời kiểm soát quyền sở hữu nghiêm ngặt để mỗi khách hàng chỉ xem, thanh toán hoặc hủy được vé của chính mình.")
    add_bullet(doc, "5. Kiểm soát truy cập dựa trên vai trò (RBAC) và quản lý đặt vé/soát vé toàn diện trên trang Quản trị: ",
               "Trang Quản trị bắt buộc đăng nhập riêng qua bộ lọc toàn cục AdminRoleAuthFilter, từ chối hoàn toàn tài khoản vai trò KhachHang, phân tách rõ quyền giữa NhanVien (vận hành phim, lịch chiếu, quản lý đơn đặt vé, thu tiền tại quầy, hoàn vé, quét mã QR soát vé) và QuanTri (toàn quyền hệ thống bao gồm quản lý tài khoản & cấp quyền).")
    add_bullet(doc, "6. Đóng gói Container hóa toàn hệ thống với Docker & Docker Compose: ",
               "Đóng gói đồng bộ toàn bộ 11 thành phần (SQL Server 2022, tác vụ khởi tạo dữ liệu tự động db-init, 06 dịch vụ đa ngôn ngữ, API Gateway và 02 ứng dụng Web MVC) giúp triển khai nhất quán trên mọi môi trường chỉ với một lệnh duy nhất.")

    # 1.3
    add_h1(doc, "1.3. Phân tích các tác nhân (Actors) và ma trận phân quyền hệ thống")
    add_para(doc, "Hệ thống Rạp Chiếu Phim CineGo phục vụ 04 nhóm tác nhân với ranh giới quyền hạn được định nghĩa rõ ràng ngay từ khâu phân tích bài toán:")

    actor_rows = [
        ["1. Khách vãng lai\n(Anonymous Visitor)", "GiaoDienKhachHang\n(Port 5254)",
         "Chưa xác thực\n(Không có Session)",
         "• Xem trang chủ, banner, danh sách Phim Đang Chiếu & Phim Sắp Chiếu.\n"
         "• Tìm kiếm phim theo từ khóa, lọc theo thể loại, xem chi tiết nội dung phim, trailer và điểm đánh giá sao của khán giả.\n"
         "• Xem thông tin giới thiệu Rạp CineGo, danh sách 05 phòng chiếu và tra cứu lịch suất chiếu theo ngày/phim/phòng.\n"
         "• Đăng ký tài khoản mới hoặc Đăng nhập.\n"
         "• BỊ CHẶN (tự động chuyển hướng sang Đăng nhập kèm returnUrl) khi bấm Chọn ghế, Đặt vé, Thanh toán, Lịch sử vé, Vé điện tử QR, Thông báo hoặc Gửi đánh giá."],
        ["2. Khách hàng thành viên\n(KhachHang)", "GiaoDienKhachHang\n(Port 5254)",
         "Cookie phiên riêng:\n.CineGo.Customer.Session\n(VaiTro = KhachHang)",
         "• Kế thừa toàn bộ quyền tra cứu của Khách vãng lai.\n"
         "• Truy cập sơ đồ ghế thời gian thực, chọn ghế (Thường, VIP, Ghế Đôi) và tạo đơn đặt vé giữ chỗ tự động trong 10 phút.\n"
         "• Thanh toán đơn đặt vé của chính mình (VNPAY, MoMo, ZaloPay, Chuyển khoản, Tiền mặt tại quầy), nhận Vé điện tử kèm mã QR định danh CINEGO-...\n"
         "• Chỉ được xem lịch sử đơn vé, vé điện tử QR, biên lai thanh toán, hủy đơn chờ thanh toán và hộp thư thông báo thuộc sở hữu MaNguoiDung của chính mình.\n"
         "• Gửi/cập nhật đánh giá 1–5 sao kèm nhận xét cho phim; cập nhật hồ sơ & đổi mật khẩu.\n"
         "• BỊ TỪ CHỐI TUYỆT ĐỐI khi cố tình đăng nhập hoặc truy cập sang cổng GiaoDienQuanTri (Port 5074)."],
        ["3. Nhân viên vận hành rạp\n(NhanVien)", "GiaoDienQuanTri\n(Port 5074)",
         "Cookie phiên riêng:\n.CineGo.Admin.Session\n(VaiTro = NhanVien)",
         "• Đăng nhập vào cổng Quản trị vận hành rạp.\n"
         "• Xem Bảng điều khiển (Dashboard) thống kê số lượng phim, suất chiếu, doanh thu, tình trạng đơn vé và trạng thái sức khỏe 6 dịch vụ SOA.\n"
         "• Quản lý Danh mục Phim & Thể loại; Quản lý 05 Phòng chiếu, Sơ đồ ghế ngồi và Lập lịch Suất chiếu.\n"
         "• Quản lý toàn bộ Đơn đặt vé khách hàng: lọc theo trạng thái/suất chiếu, xác nhận thu tiền mặt tại quầy (phát hành vé QR tự động), hủy đơn quá hạn, hoàn tiền vé và Quét/Nhập mã QR để Soát vé check-in tại cửa phòng chiếu.\n"
         "• BỊ CHẶN truy cập mô-đun Quản lý Người dùng & Phân quyền (QuanLyNguoiDungController)."],
        ["4. Quản trị viên hệ thống\n(QuanTri)", "GiaoDienQuanTri\n(Port 5074)\n& GiaoDienKhachHang",
         "Cookie phiên riêng:\n.CineGo.Admin.Session\n(VaiTro = QuanTri)",
         "• Kế thừa toàn bộ quyền vận hành nghiệp vụ của Nhân viên rạp (NhanVien).\n"
         "• Toàn quyền truy cập mô-đun Quản lý Người dùng: xem danh sách tài khoản toàn hệ thống, tạo tài khoản nhân viên mới, thay đổi vai trò (KhachHang / NhanVien / QuanTri), khóa hoặc mở khóa tài khoản vi phạm."]
    ]
    add_styled_table(doc,
                     ["Tác nhân (Actor)", "Kênh truy cập", "Cơ chế Phiên / Vai trò", "Phạm vi quyền hạn & Ràng buộc an ninh"],
                     actor_rows, col_widths=[1.3, 1.15, 1.35, 2.6],
                     caption="Bảng 1.1. Phân tích các tác nhân và ma trận phân quyền nghiệp vụ hệ thống CineGo")

    # 1.4
    add_h1(doc, "1.4. Quy trình nghiệp vụ cốt lõi (Core Business Process)")
    add_para(doc, "Quy trình nghiệp vụ xuyên suốt của Rạp Chiếu Phim CineGo từ lúc khách hàng truy cập hệ thống, xác thực tài khoản, lựa chọn suất chiếu và ghế ngồi, thực hiện giao dịch thanh toán nhận vé điện tử QR cho đến khâu nhân viên rạp kiểm soát vé tại cửa phòng chiếu được chuẩn hóa qua 06 bước khép kín:")
    add_bullet(doc, "Bước 1 — Khám phá danh mục phim & lịch chiếu: ",
               "Khách hàng duyệt danh sách phim đang chiếu, xem thông tin đạo diễn, thời lượng, trailer, điểm đánh giá trung bình và chọn khung giờ suất chiếu đang mở bán tại một trong 05 phòng chiếu của Rạp CineGo.")
    add_bullet(doc, "Bước 2 — Kiểm tra xác thực bắt buộc: ",
               "Ngay khi khách hàng yêu cầu mở sơ đồ chọn ghế của suất chiếu, hệ thống kiểm tra phiên đăng nhập. Nếu chưa đăng nhập, hệ thống chuyển hướng sang trang Đăng nhập và tự động đưa khách quay lại đúng suất chiếu vừa chọn sau khi xác thực PBKDF2 thành công.")
    add_bullet(doc, "Bước 3 — Kiểm tra giải phóng ghế quá hạn & Hiển thị sơ đồ ghế: ",
               "Hệ thống tự động rà soát và trả các ghế đang tạm giữ (DangGiu) nhưng đã quá hạn 10 phút về trạng thái Trống (Trong), sau đó hiển thị trực quan ma trận ghế theo từng hàng (A, B, C...) và loại ghế (Thường, VIP, Đôi).")
    add_bullet(doc, "Bước 4 — Khởi tạo đơn đặt vé & Khóa giữ ghế tạm thời (10 phút): ",
               "Khi khách xác nhận đặt ghế, hệ thống kiểm tra tranh chấp đồng thời; nếu tất cả ghế được chọn đều đang trống, hệ thống khởi tạo đơn đặt vé ở trạng thái Chờ thanh toán (ChoThanhToan) và chuyển các ghế sang trạng thái Đang giữ (DangGiu) với mốc ThoiGianHetHan = Now + 10 phút.")
    add_bullet(doc, "Bước 5 — Giao dịch thanh toán nguyên tử, Phát hành Vé QR & Gửi thông báo: ",
               "Khách hàng chọn phương thức thanh toán và xác nhận. Hệ thống thực thi giao dịch nguyên tử (ACID Transaction) ghi nhận biên lai ThanhCong, chuyển đơn sang Đã thanh toán (DaThanhToan) và khóa cứng ghế thành Đã đặt (DaDat); tiếp theo tự động sinh từng Vé điện tử mang mã QR duy nhất (định dạng CINEGO-{MaDatVe}-{MaGhe}-{Timestamp}-{RandomHex}) và đẩy thông báo xác nhận vào hộp thư cá nhân của khách.")
    add_bullet(doc, "Bước 6 — Đối soát tại quầy & Soát vé QR tại cửa phòng chiếu: ",
               "Khi khách đến Rạp CineGo và xuất trình mã QR trên điện thoại, Nhân viên hoặc Quản trị viên dùng chức năng Soát vé QR trên trang Quản trị để tra cứu và xác nhận Check-in, chuyển trạng thái vé từ ChuaSuDung sang DaSuDung kèm dấu thời gian ThoiGianSuDung, ngăn chặn tuyệt đối việc sử dụng lại mã vé.")

    add_figure(doc, "ch1_business_process.png",
               "Hình 1.1. Sơ đồ quy trình nghiệp vụ đặt vé trực tuyến, thanh toán và soát vé QR tại Rạp Chiếu Phim CineGo",
               width_inches=6.35)

    # 1.5
    add_h1(doc, "1.5. Đặc tả yêu cầu chức năng và yêu cầu phi chức năng")
    add_h2(doc, "1.5.1. Yêu cầu chức năng (Functional Requirements)")
    fr_rows = [
        ["FR-01", "Quản lý định danh & xác thực", "Đăng ký tài khoản (kiểm tra trùng Email), đăng nhập xác thực mật khẩu băm PBKDF2-HMAC-SHA256, quản lý hồ sơ cá nhân, đổi mật khẩu và phân quyền 3 vai trò (KhachHang, NhanVien, QuanTri)."],
        ["FR-02", "Quản lý danh mục phim, thể loại & đánh giá", "CRUD thông tin phim, gán đa thể loại (N-N), tìm kiếm/lọc phim theo trạng thái (DangChieu, SapChieu, NgungChieu), gửi đánh giá 1–5 sao (mỗi khách 1 đánh giá/phim, hỗ trợ cập nhật) và tính thống kê phân bố sao."],
        ["FR-03", "Quản lý 05 phòng chiếu, sơ đồ ghế & lịch suất chiếu", "Quản lý cấu hình 05 phòng chiếu chuẩn của Rạp CineGo, tự động sinh lưới ghế theo hàng/cột và loại ghế; lập lịch suất chiếu và tự động khởi tạo bản ghi trạng thái ghế-suất-chiếu (GheSuatChieu) với giá vé tương ứng loại ghế."],
        ["FR-04", "Đặt vé, giữ chỗ 10 phút & Vé điện tử QR", "Kiểm tra trùng ghế, tự động nhả ghế giữ quá hạn, tạo đơn đặt vé giữ ghế 10 phút, hủy đơn đặt vé, sinh vé điện tử kèm mã QR định danh và thực hiện nghiệp vụ soát vé check-in tại rạp."],
        ["FR-05", "Xử lý giao dịch thanh toán & hoàn tiền", "Thực hiện thanh toán trực tuyến hoặc xác nhận thu tiền mặt tại quầy trong giao dịch ACID nguyên tử; tra cứu hóa đơn; hỗ trợ hoàn tiền vé (HoanTien) đồng thời giải phóng ghế về trạng thái Trống để mở bán lại."],
        ["FR-06", "Hộp thư thông báo người dùng", "Tự động gửi thông báo khi thanh toán/xuất vé thành công, phát sóng thông báo khuyến mãi toàn hệ thống, đếm số thông báo chưa đọc, đánh dấu đã đọc từng tin hoặc toàn bộ hộp thư."],
        ["FR-07", "Điều phối & Hợp nhất dữ liệu qua API Gateway", "Định tuyến tập trung 10 nhóm tài nguyên REST, giám sát sức khỏe thời gian thực (Health Check) 6 dịch vụ backend và cung cấp 3 API Aggregation gộp dữ liệu xuyên ngôn ngữ."]
    ]
    add_styled_table(doc, ["Mã YC", "Nhóm chức năng", "Mô tả chi tiết yêu cầu nghiệp vụ"], fr_rows,
                     col_widths=[0.75, 1.75, 3.9], caption="Bảng 1.2. Tổng hợp các yêu cầu chức năng cốt lõi của hệ thống")

    add_h2(doc, "1.5.2. Yêu cầu phi chức năng (Non-Functional Requirements)")
    nfr_rows = [
        ["NFR-01", "Tính tương tác đa ngôn ngữ (Polyglot Interoperability)", "Các dịch vụ viết bằng C# (.NET 8), Python (FastAPI) và Node.js (Express) phải trao đổi bản tin JSON UTF-8 chuẩn hóa không phân biệt hoa thường khóa (camelCase) và hoạt động đồng bộ hoàn toàn sau Cổng API Gateway."],
        ["NFR-02", "Bảo mật xác thực & Phân quyền (Security & Privacy)", "Tuân thủ hướng dẫn NIST SP 800-63B & OWASP: mật khẩu băm PBKDF2-SHA256 100.000 vòng + Salt ngẫu nhiên 16 byte, so sánh hằng thời gian (Constant-time comparison); chống lỗ hổng IDOR giữa các khách hàng; tách biệt hoàn toàn Cookie phiên Khách hàng và Quản trị."],
        ["NFR-03", "Tính toàn vẹn giao dịch (ACID Consistency)", "Tuyệt đối không xảy ra hiện tượng bán trùng một ghế trong cùng một suất chiếu cho hai khách hàng khác nhau; giao dịch thanh toán và cập nhật trạng thái đơn/ghế phải đảm bảo nguyên tử (All-or-Nothing)."],
        ["NFR-04", "Tính chuẩn hóa dữ liệu (3NF/BCNF Data Integrity)", "Cơ sở dữ liệu không chứa bảng dư thừa ngoài phạm vi 01 rạp hoặc bảng rác không thuộc miền nghiệp vụ; 100% phòng chiếu đều có đầy đủ sơ đồ ghế và 100% suất chiếu có đầy đủ dữ liệu ghế mở bán."],
        ["NFR-05", "Khả năng đóng gói và triển khai (Portability)", "Toàn bộ hệ thống (CSDL + 6 dịch vụ + API Gateway + 2 giao diện Web) được đóng gói Dockerfile tối ưu và khởi chạy tự động qua Docker Compose mà không cần cấu hình thủ công từng ngôn ngữ trên máy chủ đích."]
    ]
    add_styled_table(doc, ["Mã YC", "Thuộc tính chất lượng", "Tiêu chí kỹ thuật cần đạt"], nfr_rows,
                     col_widths=[0.75, 1.85, 3.8], caption="Bảng 1.3. Tổng hợp các yêu cầu phi chức năng của hệ thống")


# -*- coding: utf-8 -*-

# ==============================================================================
# CHƯƠNG 2 (PHẦN A): KIẾN TRÚC TỔNG THỂ POLYGLOT SOA + gRPC, LÝ DO CHỌN NGÔN NGỮ,
# CƠ CHẾ GIAO TIẾP gRPC (HTTP/2 + PROTOBUF) & MÔ TẢ ĐẦY ĐỦ TỪNG DỊCH VỤ
# ==============================================================================

def build_chapter_2_part_a(doc):
    add_chapter_title(doc, "Chương 2", "Phân Tích Và Thiết Kế Hệ Thống")

    # --------------------------------------------------------------------------
    # 2.1. KIẾN TRÚC TỔNG THỂ POLYGLOT SOA 4 TẦNG KẾT HỢP gRPC (HTTP/2)
    # --------------------------------------------------------------------------
    add_h1(doc, "2.1. Thiết kế kiến trúc tổng thể hệ thống theo mô hình Polyglot SOA 4 tầng kết hợp gRPC")
    add_para(doc, "Hệ thống Đặt Vé Xem Phim Rạp CineGo được thiết kế theo mô hình Kiến trúc Hướng Dịch vụ Đa ngôn ngữ 4 tầng (4-Tier Polyglot Service-Oriented Architecture) sử dụng mô hình giao tiếp lai chuẩn công nghiệp (Hybrid Edge-REST & Internal-gRPC Architecture): giao tiếp HTTP/1.1 RESTful JSON ở biên ngoài phục vụ các ứng dụng giao diện Web, và giao tiếp nhị phân tốc độ cao gRPC trên nền giao thức HTTP/2 với Ngôn ngữ Định nghĩa Giao diện Protocol Buffers (IDL .proto) cho toàn bộ tầng dịch vụ bên trong. Kiến trúc dựa trên bốn trụ cột lý thuyết chính thống:")
    add_bullet(doc, "Giao thức RPC hiệu năng cao đa ngôn ngữ gRPC (CNCF / Google gRPC Specification [14], HTTP/2 RFC 9113 [15] & Protocol Buffers v3 [16]): ",
               "gRPC truyền tải các thông điệp đã được tuần tự hóa nhị phân gọn nhẹ bằng Protocol Buffers (syntax = \"proto3\") trên các luồng ghép kênh song công HTTP/2 (Multiplexed Streams over single TCP connection), cho phép các dịch vụ viết bằng C#, Python và Node.js gọi hàm từ xa với kiểu dữ liệu tĩnh chặt chẽ và độ trễ cực thấp.")
    add_bullet(doc, "Mẫu Cổng kết nối API chuyển đổi giao thức & Hợp nhất dữ liệu (API Gateway Protocol Transcoding & Aggregation — Microsoft [4], Chris Richardson [5], Roy Fielding [3]): ",
               "CongKetNoiAPI (Port 5005) đóng vai trò cổng biên duy nhất tiếp nhận yêu cầu REST/JSON chuẩn từ tầng giao diện, sau đó chuyển đổi (Transcode) sang lời gọi gRPC HTTP/2 xuống 06 dịch vụ phía sau và thực hiện gộp dữ liệu song song qua GrpcChannelPool.")
    add_bullet(doc, "Mô hình Lập trình Đa ngôn ngữ (Polyglot Programming — Martin Fowler [6]): ",
               "Mỗi dịch vụ nghiệp vụ được cài đặt bằng ngôn ngữ và runtime phù hợp tối ưu với đặc thù tải công việc của miền đó (C# .NET 8, Python FastAPI/asyncio, Node.js Event-Loop), liên kết chặt chẽ với nhau qua bộ hợp đồng chung /protos/*.proto.")
    add_bullet(doc, "Phân định ranh giới miền dữ liệu kết hợp CSDL chuẩn hóa 3NF/BCNF: ",
               "Mỗi dịch vụ chịu trách nhiệm rõ ràng trên nhóm bảng nghiệp vụ của mình trong CSDL_DatVeXemPhim (14 bảng chuẩn hóa); khi phát sinh nghiệp vụ liên miền (như Đặt vé cần khóa ghế của Suất chiếu, hoặc Thanh toán cần chốt đơn vé + phát hành mã QR + gửi thông báo), các dịch vụ giao tiếp trực tiếp với nhau qua Hợp đồng gRPC Liên dịch vụ (East-West Service-to-Service gRPC).")

    add_reference_box(doc, "Kiến trúc gRPC (HTTP/2 + Protobuf), API Gateway Transcoding & Polyglot SOA", [
        "[14] Cloud Native Computing Foundation (CNCF) & Google LLC, \"gRPC Official Documentation — Core Concepts, Architecture and Lifecycle\", 2024. Nguồn xác thực: https://grpc.io/docs/what-is-grpc/core-concepts/",
        "[15] M. Thomson and C. Benfield (Eds.), \"HTTP/2\", Internet Engineering Task Force (IETF) RFC 9113 (obsoletes RFC 7540 — Binary Framing & Stream Multiplexing), June 2022. Nguồn xác thực: https://datatracker.ietf.org/doc/html/rfc9113",
        "[16] Google LLC, \"Protocol Buffers Version 3 (proto3) Language Specification\", Google Developers Documentation, 2024. Nguồn xác thực: https://protobuf.dev/programming-guides/proto3/",
        "[4] Cesar de la Torre, Bill Wagner, Mike Rousos, \".NET Microservices: Architecture for Containerized .NET Applications\" (API Gateway pattern & gRPC inter-process communication), Microsoft Learn, v8.0, 2024. Nguồn xác thực: https://learn.microsoft.com/en-us/dotnet/architecture/microservices/",
        "[6] Martin Fowler, \"PolyglotProgramming\", Thoughtworks Architectural Bliki, 2006. Nguồn xác thực: https://martinfowler.com/bliki/PolyglotProgramming.html"
    ])

    add_para(doc, "Cấu trúc vật lý và logic của 04 tầng kiến trúc trong hệ thống CineGo (Hình 2.1) bao gồm:")
    add_bullet(doc, "Tầng 1 — Tầng Trình diễn & Tiêu thụ Dịch vụ (Service Consumers Tier): ",
               "Gồm 02 ứng dụng Web độc lập viết bằng C# ASP.NET Core 8.0 MVC là GiaoDienKhachHang (Port 5254, Cookie phiên riêng .CineGo.Customer.Session) và GiaoDienQuanTri (Port 5074, Cookie phiên riêng .CineGo.Admin.Session cùng bộ lọc phân quyền RBAC AdminRoleAuthFilter). Hai giao diện chỉ giao tiếp với duy nhất cổng 5005 của API Gateway qua HTTP/1.1 REST + JSON.")
    add_bullet(doc, "Tầng 2 — Tầng Cổng kết nối & Chuyển đổi giao thức gRPC (REST-to-gRPC API Gateway Tier): ",
               "Ứng dụng CongKetNoiAPI (C# ASP.NET Core 8.0, Port 5005) quản lý GrpcChannelPool duy trì các kênh kết nối HTTP/2 (h2c) bền vững tới cả 06 máy chủ gRPC phía sau, thực hiện chuyển đổi mọi yêu cầu REST sang lời gọi gRPC (CineGoServiceNode.InvokeOperation), gộp dữ liệu đa luồng HTTP/2 (/api/aggregation/*) và kiểm tra sức khỏe gRPC (/api/gateway/health -> CheckHealth RPC).")
    add_bullet(doc, "Tầng 3 — Tầng 06 Dịch vụ Nghiệp vụ Đa ngôn ngữ giao tiếp qua gRPC (Polyglot gRPC Business Services Tier): ",
               "Gồm 06 dịch vụ tự chủ trên 03 ngôn ngữ, mỗi dịch vụ mở cổng gRPC HTTP/2 chuyên dụng song song cổng HTTP chẩn đoán: Nhóm C# .NET 8 (DichVuQuanLyNguoiDung - gRPC :6244 / HTTP :5244; DichVuDatVe - gRPC :6086 / HTTP :5086); Nhóm Python FastAPI + grpc.aio (DichVuQuanLyPhim - gRPC :6081 / HTTP :5081; DichVuQuanLySuatChieu - gRPC :6053 / HTTP :5053); Nhóm Node.js + @grpc/grpc-js (DichVuThanhToan - gRPC :6087 / HTTP :5087; DichVuThongBao - gRPC :6089 / HTTP :5089).")
    add_bullet(doc, "Tầng 4 — Tầng Lưu trữ Dữ liệu Chuẩn hóa (Normalized Data Persistence Tier): ",
               "Microsoft SQL Server 2022 quản lý cơ sở dữ liệu CSDL_DatVeXemPhim gồm đúng 14 bảng chuẩn hóa 3NF/BCNF (đã loại bỏ hoàn toàn bảng thừa RapChieu).")

    add_figure(doc, "ch2_polyglot_soa_architecture.png",
               "Hình 2.1. Sơ đồ kiến trúc tổng thể hệ thống Đặt Vé Xem Phim Rạp CineGo theo mô hình Polyglot SOA 4 tầng kết hợp gRPC (HTTP/2 + Protobuf)",
               width_inches=6.35)

    # --------------------------------------------------------------------------
    # 2.2. TỪNG DỊCH VỤ VIẾT BẰNG NGÔN NGỮ GÌ, TẠI SAO CHỌN & THAM KHẢO Ở ĐÂU
    # --------------------------------------------------------------------------
    add_h1(doc, "2.2. Ngôn ngữ lập trình của từng dịch vụ, lý do lựa chọn công nghệ và nguồn tham khảo xác thực")
    add_para(doc, "Bảng 2.1 tổng hợp đầy đủ ngôn ngữ lập trình, framework xử lý, thư viện gRPC, cổng lắng nghe (HTTP & gRPC HTTP/2) và cơ sở lý thuyết lựa chọn công nghệ của toàn bộ 09 thành phần phần mềm trong hệ thống CineGo:")

    lang_rows = [
        ["1. CongKetNoiAPI\n(gRPC API Gateway)", "HTTP :5005", "C# 12\n(ASP.NET Core 8.0)", "Kestrel + Grpc.Net.Client\n(SocketsHttpHandler HTTP/2)",
         "SocketsHttpHandler của .NET 8 hỗ trợ ghép kênh HTTP/2 (EnableMultipleHttp2Connections) và KeepAlive Ping tối ưu cho cổng chuyển đổi REST-to-gRPC chịu tải cao. Tham khảo: Microsoft Learn [4], [10], [14]."],
        ["2. DichVuQuanLyNguoiDung", "gRPC :6244\n(HTTP :5244)", "C# 12\n(ASP.NET Core 8.0)", "Grpc.AspNetCore + EF Core 8 +\nSystem.Security.Cryptography",
         "Cài đặt gốc đạt chuẩn FIPS cho PBKDF2-HMAC-SHA256 (Rfc2898DeriveBytes.Pbkdf2) và so sánh hằng thời gian FixedTimeEquals chống Timing Attack; ép kiểu tĩnh an toàn cho định danh & RBAC. Tham khảo: NIST SP 800-63B [7], Microsoft [10]."],
        ["3. DichVuDatVe\n(Gộp Vé điện tử QR)", "gRPC :6086\n(HTTP :5086)", "C# 12\n(ASP.NET Core 8.0)", "Grpc.AspNetCore (Server) +\nGrpc.Net.ClientFactory (Client) +\nEF Core 8",
         "Đóng vai trò nút giao gRPC trung tâm: vừa là gRPC Client gọi sang Python (:6053) khóa ghế 10 phút, vừa là gRPC Server (DatVeGrpc) phục vụ Node.js (:6087) chốt đơn & sinh mã QR; kiểu decimal 128-bit tính tiền chính xác tuyệt đối. Tham khảo: Microsoft [4], [10]."],
        ["4. DichVuQuanLyPhim\n(Gộp Đánh giá 1–5 sao)", "gRPC :6081\n(HTTP :5081)", "Python 3.12 / 3.13\n(FastAPI + grpcio)", "Uvicorn ASGI + grpc.aio +\npyodbc (ODBC 17/18)",
         "Kết hợp vòng lặp bất đồng bộ asyncio của Uvicorn và máy chủ grpc.aio ngay trong cùng tiến trình lifespan; xử lý truy vấn danh mục phim, lọc từ khóa, ánh xạ thể loại N-N và thống kê phân bố sao cực kỳ gọn nhẹ. Tham khảo: FastAPI [11], gRPC Python [14]."],
        ["5. DichVuQuanLySuatChieu\n(Gộp Phòng chiếu & Ghế)", "gRPC :6053\n(HTTP :5053)", "Python 3.12 / 3.13\n(FastAPI + grpcio)", "Uvicorn ASGI + grpc.aio +\npyodbc (SuatChieuGrpc)",
         "Thế mạnh xử lý ma trận dữ liệu của Python giúp thuật toán sinh lưới 152 ghế của 5 phòng chiếu và nhân bản 952 ghế-suất-chiếu súc tích; đồng thời cung cấp hợp đồng nhị phân SuatChieuGrpc giữ/nhả ghế với thời gian phản hồi ~13ms. Tham khảo: FastAPI [11], Fowler [6]."],
        ["6. DichVuThanhToan", "gRPC :6087\n(HTTP :5087)", "JavaScript (ES2023)\nNode.js 20/22 + Express", "V8 Event-Loop +\n@grpc/grpc-js (Server/Client) +\nnode-mssql",
         "Tác vụ điều phối thanh toán thuần I/O-bound: thư viện thuần JS @grpc/grpc-js trên V8 Event-Loop cho phép gọi chuỗi gRPC bất đồng bộ sang C# DatVeGrpc (:6086) và Node ThongBaoGrpc (:6089) không chặn luồng với mức tiêu thụ RAM rất thấp. Tham khảo: Node.js Docs [12], gRPC Node [14]."],
        ["7. DichVuThongBao", "gRPC :6089\n(HTTP :5089)", "JavaScript (ES2023)\nNode.js 20/22 + Express", "V8 Event-Loop +\n@grpc/grpc-js (ThongBaoGrpc) +\nnode-mssql",
         "Phục vụ hợp đồng ThongBaoGrpc.GuiThongBaoNoiBo và các truy vấn đếm thông báo chưa đọc tần suất cao với độ trễ tối thiểu trên kiến trúc sự kiện bất đồng bộ của Node.js. Tham khảo: OpenJS Node.js Docs [12]."],
        ["8. GiaoDienKhachHang\n(Customer Web Consumer)", "HTTP :5254", "C# 12\n(ASP.NET Core 8.0 MVC)", "Razor SSR + Cookie Session +\nSoaGatewayClient",
         "Kết xuất giao diện HTML chuẩn SEO, tích hợp Anti-Forgery Token chống CSRF, kiểm soát bắt buộc đăng nhập đặt vé và chống IDOR vé cá nhân. Tham khảo: Microsoft ASP.NET Core Docs [10]."],
        ["9. GiaoDienQuanTri\n(Admin Web Consumer)", "HTTP :5074", "C# 12\n(ASP.NET Core 8.0 MVC)", "Razor SSR + IActionFilter RBAC +\nSoaGatewayClient",
         "Bộ lọc toàn cục AdminRoleAuthFilter (IActionFilter) kiểm soát nghiêm ngặt phân quyền NhanVien / QuanTri và chặn KhachHang ở mọi Controller quản trị. Tham khảo: Microsoft Docs [10], NIST RBAC [8]."]
    ]
    add_styled_table(doc,
                     ["Thành phần / Dịch vụ", "Cổng mạng", "Ngôn ngữ & Framework", "Runtime & Thư viện gRPC", "Lý do lựa chọn kỹ thuật & Nguồn tham khảo"],
                     lang_rows, col_widths=[1.32, 0.72, 1.20, 1.26, 1.90],
                     caption="Bảng 2.1. Tổng hợp ngôn ngữ lập trình, thư viện gRPC và lý do lựa chọn công nghệ cho từng dịch vụ")

    add_reference_box(doc, "Tài liệu chính thống xác thực cho lựa chọn C# .NET 8 gRPC, Python FastAPI/grpc.aio & Node.js @grpc/grpc-js", [
        "[10] Microsoft Corporation, \"gRPC services with C# and ASP.NET Core 8.0 — Kestrel HTTP/2 endpoints, Grpc.AspNetCore & GrpcClientFactory\", Microsoft Learn, 2024. Nguồn xác thực: https://learn.microsoft.com/en-us/aspnet/core/grpc/?view=aspnetcore-8.0",
        "[11] Sebastián Ramírez, \"FastAPI Official Documentation (Lifespan Events & ASGI Concurrency)\" (https://fastapi.tiangolo.com/) & gRPC Authors, \"gRPC Python AsyncIO API (grpc.aio)\" (https://grpc.github.io/grpc/python/grpc_asyncio.html).",
        "[12] OpenJS Foundation, \"Node.js Non-Blocking Event Loop Documentation\" (https://nodejs.org/en/learn/asynchronous-work/overview-of-blocking-vs-non-blocking) & CNCF gRPC, \"@grpc/grpc-js Pure JavaScript gRPC Implementation\" (https://github.com/grpc/grpc-node)."
    ])

    # --------------------------------------------------------------------------
    # 2.3. CƠ CHẾ GIAO TIẾP LIÊN DỊCH VỤ BẰNG gRPC (HTTP/2 + PROTOCOL BUFFERS)
    # --------------------------------------------------------------------------
    add_h1(doc, "2.3. Thiết kế cơ chế giao tiếp giữa các dịch vụ thông qua gRPC (HTTP/2 + Protocol Buffers)")
    add_para(doc, "Trong hệ thống CineGo, toàn bộ giao tiếp từ Cổng kết nối CongKetNoiAPI xuống 06 dịch vụ backend cũng như toàn bộ giao tiếp trực tiếp giữa các dịch vụ nghiệp vụ với nhau đều được thực hiện thông qua giao thức gRPC trên nền HTTP/2 không mã hóa nội bộ (Cleartext HTTP/2 — h2c theo chuẩn RFC 9113 [15]) và tuần tự hóa nhị phân Protocol Buffers phiên bản 3 (proto3 [16]). Kiến trúc giao tiếp gRPC của hệ thống được tổ chức thành 02 chiều rõ rệt (Hình 2.2):")

    add_h2(doc, "2.3.1. Giao tiếp gRPC chiều Bắc – Nam (North–South): REST-to-gRPC Transcoding & HTTP/2 Multiplexing tại CongKetNoiAPI")
    add_para(doc, "Theo hướng dẫn thiết kế API Gateway cho hệ thống gRPC của Microsoft Learn [4], [10], các trình duyệt và ứng dụng Web MVC ở biên ngoài tương tác thuận tiện nhất qua HTTP/1.1 REST + JSON, trong khi mạng nội bộ phía sau Gateway cần hiệu năng nhị phân của gRPC. Tại CongKetNoiAPI (Port 5005), lớp GrpcChannelPool khởi tạo và giữ sống các kênh GrpcChannel kết nối HTTP/2 bền vững tới 06 cổng gRPC (:6244, :6081, :6053, :6086, :6087, :6089) với cơ chế ghép luồng EnableMultipleHttp2Connections = true và KeepAlivePingDelay = 30s:")
    add_bullet(doc, "Chuyển đổi giao thức (Protocol Transcoding): ",
               "Khi GiaoDienKhachHang hoặc GiaoDienQuanTri gọi tới http://localhost:5005/api/{serviceKey}/..., ReverseProxyController đóng gói phương thức, đường dẫn đích, chuỗi truy vấn và thân bản tin vào thông điệp nhị phân GrpcOperationRequest (định nghĩa trong cinego_gateway.proto), gửi qua kênh HTTP/2 tới hàm từ xa CineGoServiceNode.InvokeOperation của dịch vụ đích và gắn nhãn xác thực giao vận X-CineGo-Transport: gRPC-HTTP2-Protobuf trên phản hồi.")
    add_bullet(doc, "Gộp dữ liệu đa luồng HTTP/2 (gRPC Multiplexing Aggregation): ",
               "GatewayAggregatorService phát đồng thời nhiều lời gọi InvokeOperationAsync bằng Task.WhenAll trên cùng các kênh HTTP/2 đã mở sẵn tới Python (:6081, :6053), C# (:6086) và Node.js (:6087), triệt tiêu hoàn toàn chi phí bắt tay TCP 3 bước lặp lại (TCP Handshake Overhead).")
    add_bullet(doc, "Thăm dò sức khỏe gRPC (gRPC Health Checking): ",
               "Endpoint /api/gateway/health gọi trực tiếp hàm từ xa CineGoServiceNode.CheckHealthAsync có đặt hạn thời gian (Deadline 4 giây) tới cả 06 máy chủ gRPC để xác thực trạng thái vận hành HTTP/2 thực tế.")

    add_h2(doc, "2.3.2. Giao tiếp gRPC chiều Đông – Tây (East–West): Các dịch vụ nghiệp vụ gọi trực tiếp nhau bằng Hợp đồng .proto định kiểu mạnh")
    add_para(doc, "Điểm cốt lõi thể hiện sức mạnh của gRPC đa ngôn ngữ trong hệ thống CineGo là các dịch vụ nghiệp vụ KHÔNG truy cập chéo vào bảng dữ liệu thuộc quyền ghi của dịch vụ khác, mà gọi hàm từ xa trực tiếp sang nhau thông qua 03 hợp đồng gRPC chuyên biệt:")
    add_bullet(doc, "1. Luồng Đặt vé & Giữ ghế 10 phút — C# DichVuDatVe (:6086) gọi gRPC sang Python DichVuQuanLySuatChieu (:6053): ",
               "Khi khách hàng đặt vé, DichVuDatVe (C#) sử dụng stub sinh tự động từ tệp suatchieu_service.proto để gọi hàm SuatChieuGrpc.KiemTraVaGiuGheAsync sang tiến trình Python (:6053). Dịch vụ Python tự động nhả các ghế giữ quá hạn, kiểm tra tranh chấp, khóa các ghế được chọn sang trạng thái DangGiu trong 10 phút và trả mảng thông điệp nhị phân ThongTinGheGiu (gồm mã ghế, vị trí hàng/số, loại ghế, đơn giá) về cho C# lưu đơn ChoThanhToan.")
    add_bullet(doc, "2. Luồng Thanh toán, Chốt ghế & Xuất vé QR — Node.js DichVuThanhToan (:6087) gọi chuỗi gRPC sang C# (:6086) -> Python (:6053) và Node.js (:6089): ",
               "Khi xử lý giao dịch thanh toán, người dùng/giao diện chỉ cần gửi duy nhất 01 yêu cầu thanh toán. Bên trong DichVuThanhToan (Node.js) tự động điều phối 03 cuộc gọi gRPC liên tiếp:\n"
               "  (a) Gọi DatVeGrpc.LayDonChoThanhToan (datve_service.proto) sang C# DichVuDatVe (:6086) để kiểm chứng trạng thái đơn và số tiền.\n"
               "  (b) Sau khi ghi biên lai vào bảng ThanhToan, Node.js gọi DatVeGrpc.XacNhanThanhToanVaPhatHanhVe sang C# (:6086); tại đây C# chuyển đơn sang DaThanhToan, gọi tiếp gRPC SuatChieuGrpc.CapNhatTrangThaiGhe('DaDat') sang Python (:6053) để khóa cứng ghế, đồng thời sinh bộ mã QR vé điện tử CINEGO-... trả về cho Node.js.\n"
               "  (c) Node.js gọi tiếp ThongBaoGrpc.GuiThongBaoNoiBo (thongbao_service.proto) sang DichVuThongBao (:6089) để tự động đẩy thông báo xác nhận vé QR vào hộp thư khách hàng.")
    add_bullet(doc, "3. Luồng Hoàn tiền & Giải phóng ghế — Node.js (:6087) gọi gRPC sang C# (:6086) -> Python (:6053): ",
               "Khi hoàn tiền vé, DichVuThanhToan cập nhật biên lai sang HoanTien rồi gọi gRPC DatVeGrpc.HuyDonKhiHoanTien sang C# (:6086); dịch vụ C# hủy đơn đặt vé, vô hiệu hóa các mã vé QR liên quan sang DaHuy và gọi tiếp gRPC SuatChieuGrpc.CapNhatTrangThaiGhe('Trong') sang Python (:6053) để mở bán lại ghế ngay lập tức.")

    add_figure(doc, "ch2_interservice_communication.png",
               "Hình 2.2. Sơ đồ cơ chế giao tiếp gRPC đa ngôn ngữ trong hệ thống CineGo: Chuyển đổi REST-to-gRPC tại Gateway và Chuỗi gọi gRPC Liên dịch vụ Đông–Tây",
               width_inches=6.35)

    grpc_adv_rows = [
        ["Định dạng tuần tự hóa", "Nhị phân Protocol Buffers (proto3) định danh trường bằng thẻ số (Field Tag 1, 2, 3...), kích thước nhỏ hơn JSON 3–5 lần, tốc độ giải mã cực nhanh.", "Giảm tối đa độ trễ trong chuỗi gọi liên tiếp Node.js -> C# -> Python khi khách bấm thanh toán."],
        ["Giao thức tầng giao vận", "HTTP/2 Binary Framing & Multiplexing (RFC 9113) gửi hàng trăm RPC đồng thời trên duy nhất 01 kết nối TCP bền vững, không bị Head-of-Line Blocking ở tầng HTTP.", "GrpcChannelPool tại CongKetNoiAPI gộp dữ liệu song song từ nhiều dịch vụ chỉ mất ~13–50ms."],
        ["Kiểm soát Hợp đồng đa ngôn ngữ", "Một nguồn sự thật duy nhất (Single Source of Truth) trong thư mục /protos/*.proto; tự động sinh mã Stub/Base cho C# (Grpc.Tools), Python (grpc_tools.protoc) và nạp động cho Node.js (@grpc/proto-loader).", "Đảm bảo C#, Python và Node.js không bao giờ lệch tên trường hay kiểu dữ liệu khi giao tiếp."],
        ["Khả năng tương thích giao diện Web", "Kết hợp REST/JSON ở biên ngoài (Web MVC -> Gateway :5005) và gRPC thuần ở bên trong (Gateway -> Services & Service -> Service).", "Giữ nguyên sự đơn giản cho tầng giao diện và công cụ kiểm thử mà vẫn đạt hiệu năng gRPC ở toàn bộ lõi nghiệp vụ."]
    ]
    add_styled_table(doc, ["Đặc trưng kỹ thuật", "Cơ chế hoạt động của gRPC (HTTP/2 + Protobuf)", "Hiệu quả thực tế đạt được trong hệ thống CineGo"],
                     grpc_adv_rows, col_widths=[1.4, 2.7, 2.3],
                     caption="Bảng 2.2. Phân tích ưu thế kỹ thuật của cơ chế giao tiếp gRPC (HTTP/2 + Protobuf) áp dụng trong hệ thống")

    # --------------------------------------------------------------------------
    # 2.4. MÔ TẢ ĐẦY ĐỦ CHỨC NĂNG CỦA TỪNG DỊCH VỤ TRONG HỆ THỐNG
    # --------------------------------------------------------------------------
    add_h1(doc, "2.4. Mô tả đầy đủ chức năng, phạm vi dữ liệu và hợp đồng gRPC của từng dịch vụ")
    add_para(doc, "Hệ thống Rạp Chiếu Phim CineGo vận hành với 01 Cổng kết nối gRPC API Gateway, 06 Dịch vụ Nghiệp vụ Đa ngôn ngữ độc lập và 02 Ứng dụng Web MVC Tiêu thụ Dịch vụ. Dưới đây là mô tả chi tiết đầy đủ chức năng của từng thành phần:")

    add_h2(doc, "2.4.1. Cổng kết nối gRPC API Gateway — CongKetNoiAPI (C# ASP.NET Core 8.0 — Port 5005)")
    add_bullet(doc, "Ngôn ngữ & Công nghệ: ", "C# (.NET 8.0 Web API + Grpc.Net.Client + Google.Protobuf), lắng nghe HTTP tại cổng 5005. Không kết nối trực tiếp CSDL.")
    add_bullet(doc, "Chức năng chi tiết: ",
               "(1) Quản lý GrpcChannelPool kết nối HTTP/2 bền vững tới 06 máy chủ gRPC (:6244, :6081, :6053, :6086, :6087, :6089); "
               "(2) Chuyển đổi giao thức biên REST-to-gRPC cho toàn bộ 10 tiền tố tài nguyên (/api/nguoidung, /api/phim, /api/danhgia, /api/suatchieu, /api/phongchieu, /api/ghe, /api/datve, /api/vedientu, /api/thanhtoan, /api/thongbao) qua hợp đồng CineGoServiceNode.InvokeOperation; "
               "(3) Giám sát sức khỏe thời gian thực 6 dịch vụ qua RPC CheckHealth (/api/gateway/health); "
               "(4) Cung cấp 03 API Aggregation hợp nhất dữ liệu song song qua HTTP/2 Multiplexing (/api/aggregation/phim/{id}, /api/aggregation/suatchieu/{id}/ghe, /api/aggregation/datve/{id}).")

    add_h2(doc, "2.4.2. Dịch vụ Quản lý Người dùng — DichVuQuanLyNguoiDung (C# .NET 8 — gRPC :6244 / HTTP :5244)")
    add_bullet(doc, "Ngôn ngữ, Hợp đồng gRPC & Bảng dữ liệu: ",
               "Viết bằng C# (.NET 8.0 + Grpc.AspNetCore + EF Core 8), thực thi dịch vụ gRPC CineGoServiceNode trên cổng HTTP/2 6244, sở hữu độc quyền bảng NguoiDung.")
    add_bullet(doc, "Chức năng nghiệp vụ đầy đủ: ",
               "(1) Đăng ký tài khoản mới có kiểm tra trùng Email, sinh muối mật mã học ngẫu nhiên 16 byte và băm mật khẩu một chiều bằng PBKDF2-HMAC-SHA256 (100.000 vòng lặp); "
               "(2) Đăng nhập xác thực mật khẩu bằng phép so sánh hằng thời gian CryptographicOperations.FixedTimeEquals, kiểm tra tài khoản bị khóa và tự động nâng cấp định dạng hash cũ lên PBKDF2; "
               "(3) Xem và cập nhật thông tin hồ sơ cá nhân (luôn ẩn trường MatKhauHash ở mọi phản hồi), đổi mật khẩu có xác minh mật khẩu hiện tại; "
               "(4) Cung cấp chức năng quản trị danh sách người dùng, cấp/thay đổi vai trò RBAC (KhachHang, NhanVien, QuanTri), khóa/mở khóa hoặc xóa tài khoản.")

    add_h2(doc, "2.4.3. Dịch vụ Đặt vé & Vé điện tử QR — DichVuDatVe (C# .NET 8 — gRPC :6086 / HTTP :5086)")
    add_bullet(doc, "Ngôn ngữ, Hợp đồng gRPC & Bảng dữ liệu: ",
               "Viết bằng C# (.NET 8.0 + Grpc.AspNetCore + Grpc.Net.ClientFactory + EF Core 8), mở cổng gRPC HTTP/2 6086 cung cấp đồng thời 02 dịch vụ gRPC là CineGoServiceNode (cho Gateway) và DatVeGrpc (datve_service.proto — phục vụ DichVuThanhToan Node.js), đồng thời đóng vai trò gRPC Client gọi sang SuatChieuGrpc (Python :6053). Quản lý chính 03 bảng: DatVe, ChiTietDatVe và VeDienTu.")
    add_bullet(doc, "Chức năng nghiệp vụ đầy đủ: ",
               "(1) Tạo đơn đặt vé mới: Gọi gRPC SuatChieuGrpc.KiemTraVaGiuGhe sang dịch vụ Python (:6053) để tự nhả ghế quá hạn và khóa ghế DangGiu trong 10 phút, sau đó tính tổng tiền decimal chính xác và lưu đơn trạng thái ChoThanhToan; "
               "(2) Tra cứu toàn bộ đơn đặt vé (lọc theo trạng thái/suất chiếu cho Quản trị), tra cứu lịch sử đơn theo mã người dùng và chi tiết từng đơn; "
               "(3) Phục vụ RPC Đông–Tây LayDonChoThanhToan và XacNhanThanhToanVaPhatHanhVe cho dịch vụ Thanh toán Node.js: chuyển đơn sang DaThanhToan, gọi gRPC sang Python chốt ghế DaDat và phát hành lũy đẳng (Idempotent) bộ Vé điện tử mang mã QR định danh duy nhất CINEGO-{MaDatVe}-{MaChiTiet}-{ViTriGhe}-{RandomHex}; "
               "(4) Hủy đơn đặt vé & phục vụ RPC Đông–Tây HuyDonKhiHoanTien: chuyển đơn và vé điện tử sang DaHuy, gọi gRPC sang Python giải phóng ghế về Trong; "
               "(5) Nghiệp vụ Soát vé QR Check-in tại cửa phòng chiếu (KiemTraVaSoatVeAsync): kiểm tra mã QR hợp lệ, chặn vé đã hủy hoặc đã quét trước đó (báo rõ ngày giờ đã sử dụng), chuyển vé hợp lệ sang DaSuDung kèm dấu thời gian NgaySuDung.")

    add_h2(doc, "2.4.4. Dịch vụ Quản lý Phim & Đánh giá Phim — DichVuQuanLyPhim (Python FastAPI/gRPC — gRPC :6081 / HTTP :5081)")
    add_bullet(doc, "Ngôn ngữ, Hợp đồng gRPC & Bảng dữ liệu: ",
               "Viết bằng Python 3.12/3.13 (FastAPI + Uvicorn ASGI + grpc.aio + pyodbc), lắng nghe gRPC HTTP/2 tại cổng 6081 (CineGoServiceNode), quản lý trọn vẹn 04 bảng miền nội dung điện ảnh: Phim, TheLoai, Phim_TheLoai và DanhGiaPhim.")
    add_bullet(doc, "Chức năng nghiệp vụ đầy đủ: ",
               "(1) Quản lý Danh mục Phim: Liệt kê phim kèm danh sách thể loại, điểm sao trung bình và tổng lượt đánh giá; tìm kiếm theo từ khóa tên phim/đạo diễn/diễn viên, lọc theo trạng thái (DangChieu, SapChieu, NgungChieu) và thể loại; thêm mới phim, cập nhật phim kèm ánh xạ đa thể loại N-N, xóa phim an toàn (tự chuyển sang NgungChieu nếu phim đã phát sinh vé lịch sử); "
               "(2) Quản lý Thể loại phim: Xem danh sách thể loại kèm bộ đếm số lượng phim, thêm/sửa/xóa thể loại; "
               "(3) Quản lý Đánh giá 1–5 sao & Thống kê: Gửi đánh giá theo cơ chế Upsert (tự động cập nhật nếu khách đã đánh giá phim đó trước đây), liệt kê bình luận kèm tên khán giả, tính thống kê điểm trung bình và phân bố chi tiết từ 1 sao đến 5 sao, xóa bình luận vi phạm.")

    add_h2(doc, "2.4.5. Dịch vụ Quản lý Phòng chiếu, Suất chiếu & Ghế ngồi — DichVuQuanLySuatChieu (Python FastAPI/gRPC — gRPC :6053 / HTTP :5053)")
    add_bullet(doc, "Ngôn ngữ, Hợp đồng gRPC & Bảng dữ liệu: ",
               "Viết bằng Python 3.12/3.13 (FastAPI + Uvicorn + grpc.aio + pyodbc), mở cổng gRPC HTTP/2 6053 thực thi đồng thời 02 hợp đồng gRPC là CineGoServiceNode (cho Gateway) và SuatChieuGrpc (suatchieu_service.proto — phục vụ DichVuDatVe C#). Quản lý 04 bảng hạ tầng rạp: PhongChieu, GheNgoi, SuatChieu và GheSuatChieu (đã loại bỏ hoàn toàn bảng RapChieu thừa).")
    add_bullet(doc, "Chức năng nghiệp vụ đầy đủ: ",
               "(1) Quản lý 05 Phòng chiếu tiêu chuẩn của Rạp CineGo (Standard 2D, IMAX Laser, Gold Class VIP, Couple Sweetbox) và tự động sinh lưới ghế vật lý (GheNgoi) phân hạng Thường / VIP / Đôi; "
               "(2) Quản lý Lịch Suất chiếu: Lọc lịch mở bán theo phim/phòng/ngày chiếu, thêm suất chiếu mới tự động tính giờ kết thúc và tự động nhân bản toàn bộ ghế của phòng sang bảng GheSuatChieu theo bậc giá từng loại ghế; "
               "(3) Truy vấn sơ đồ ghế thời gian thực kết hợp tự động giải phóng ghế giữ quá hạn 10 phút về trạng thái Trong; "
               "(4) Thực thi 03 hàm RPC Đông–Tây định kiểu mạnh cho dịch vụ Đặt vé C#: KiemTraVaGiuGhe (kiểm tra tranh chấp và khóa ghế DangGiu 10 phút), CapNhatTrangThaiGhe (chốt ghế DaDat hoặc trả ghế về Trong) và LayTomTatSuatChieu.")

    add_h2(doc, "2.4.6. Dịch vụ Thanh toán & Hoàn tiền — DichVuThanhToan (Node.js Express/gRPC — gRPC :6087 / HTTP :5087)")
    add_bullet(doc, "Ngôn ngữ, Hợp đồng gRPC & Bảng dữ liệu: ",
               "Viết bằng JavaScript (Node.js 20/22 + Express.js + @grpc/grpc-js + @grpc/proto-loader + node-mssql), mở cổng gRPC 6087 cho Gateway, đồng thời sở hữu 02 gRPC Clients kết nối trực tiếp tới DatVeGrpc (C# :6086) và ThongBaoGrpc (Node.js :6089). Sở hữu độc quyền bảng ThanhToan.")
    add_bullet(doc, "Chức năng nghiệp vụ đầy đủ: ",
               "(1) Tra cứu danh sách giao dịch thanh toán, lọc theo phương thức/trạng thái, xem chi tiết biên lai theo mã giao dịch hoặc mã đơn đặt vé; "
               "(2) Thực thi và điều phối quy trình Thanh toán qua chuỗi gRPC đa ngôn ngữ: Gọi gRPC sang C# (:6086) kiểm tra đơn -> Ghi biên lai ThanhCong (mã chuẩn TXN-{PHUONGTHUC}-{TIMESTAMP}-{MADATVE}) vào bảng ThanhToan -> Gọi gRPC XacNhanThanhToanVaPhatHanhVe sang C# (:6086) để chốt đơn, chốt ghế qua Python (:6053) và sinh vé QR -> Gọi gRPC GuiThongBaoNoiBo sang Node.js (:6089) gửi thông báo xác nhận vé; "
               "(3) Thực thi nghiệp vụ Hoàn tiền vé (hoan-tien): Đổi trạng thái biên lai sang HoanTien và gọi gRPC HuyDonKhiHoanTien sang C# (:6086) -> Python (:6053) để hủy vé QR và giải phóng ghế về trạng thái Trống.")

    add_h2(doc, "2.4.7. Dịch vụ Hộp thư Thông báo — DichVuThongBao (Node.js Express/gRPC — gRPC :6089 / HTTP :5089)")
    add_bullet(doc, "Ngôn ngữ, Hợp đồng gRPC & Bảng dữ liệu: ",
               "Viết bằng JavaScript (Node.js 20/22 + Express.js + @grpc/grpc-js + node-mssql), mở cổng gRPC 6089 phục vụ cả CineGoServiceNode (Gateway) và ThongBaoGrpc (thongbao_service.proto — nhận thông báo nội bộ từ DichVuThanhToan). Sở hữu độc quyền bảng ThongBao.")
    add_bullet(doc, "Chức năng nghiệp vụ đầy đủ: ",
               "Nhận lệnh tạo thông báo tự động qua RPC GuiThongBaoNoiBo khi khách đặt vé/thanh toán thành công; gửi thông báo cá nhân hoặc phát sóng thông báo khuyến mãi đồng loạt tới toàn bộ tài khoản đang hoạt động (gui-tat-ca); liệt kê hộp thư cá nhân, đếm nhanh số thông báo chưa đọc (chua-doc), đánh dấu đã đọc từng tin hoặc toàn bộ hộp thư và xóa thông báo.")

    add_h2(doc, "2.4.8. Hai ứng dụng Web MVC Tiêu thụ Dịch vụ (GiaoDienKhachHang :5254 & GiaoDienQuanTri :5074)")
    add_bullet(doc, "1. GiaoDienKhachHang (C# ASP.NET Core 8.0 MVC — Port 5254): ",
               "Giao diện đặt vé trực tuyến dành cho khán giả với khung hiển thị Poster chuẩn tỷ lệ điện ảnh 2:3; cho phép khách vãng lai xem phim, phòng chiếu và lịch chiếu công khai nhưng bắt buộc đăng nhập tài khoản trước khi chọn ghế, đặt vé, thanh toán, xem lịch sử vé, xem mã QR hoặc gửi đánh giá; áp dụng kiểm tra quyền sở hữu MaNguoiDung nghiêm ngặt chống lỗ hổng IDOR để khách hàng chỉ xem và thao tác được trên vé của chính mình.")
    add_bullet(doc, "2. GiaoDienQuanTri (C# ASP.NET Core 8.0 MVC — Port 5074): ",
               "Cổng điều hành rạp được bảo vệ toàn cục bởi AdminRoleAuthFilter (chặn khách chưa đăng nhập và chặn hoàn toàn tài khoản KhachHang; phân quyền rõ giữa NhanVien và QuanTri). Bao gồm đầy đủ 07 phân hệ: Dashboard thống kê & giám sát 6 kênh gRPC, Quản lý Phim & Thể loại, Quản lý 5 Phòng chiếu & Sơ đồ ghế, Quản lý Lịch Suất chiếu, Quản lý Đặt vé (xác nhận thu tiền mặt tại quầy, hoàn vé, hủy đơn) tích hợp Máy quét Soát vé QR Check-in, Giám sát Cổng gRPC Gateway và Quản lý Người dùng/Phân quyền.")

    add_h2(doc, "2.4.9. Phối hợp quy trình qua 04 dịch vụ gRPC và Tái sử dụng dịch vụ dùng chung")
    add_para(doc, "Tuân thủ nguyên lý Service Composability và Service Reusability của Thomas Erl [2], kiến trúc CineGo chứng minh hai năng lực cốt lõi: (1) Một quy trình nghiệp vụ đơn lẻ phối hợp xuyên suốt cả 04 dịch vụ đa ngôn ngữ: Đặt vé (C# DichVuDatVe) -> Giữ ghế 10 phút (Python DichVuQuanLySuatChieu) -> Thanh toán (Node.js DichVuThanhToan) -> Chốt đơn & Phát hành QR (C# DichVuDatVe) -> Đẩy thông báo hộp thư (Node.js DichVuThongBao); và (2) Hai quy trình nghiệp vụ độc lập là Quy trình Đặt vé trực tuyến và Quy trình Hủy đơn / Hoàn tiền tại rạp cùng tái sử dụng chung 02 dịch vụ lõi là DichVuDatVe (DatVeGrpc) và DichVuQuanLySuatChieu (SuatChieuGrpc) mà không nhân bản logic nghiệp vụ.")

    add_figure(doc, "ch2_reuse_orchestration.png",
               "Hình 2.8. Sơ đồ phối hợp 4 dịch vụ gRPC và Tái sử dụng dịch vụ dùng chung giữa 2 quy trình Đặt vé và Hoàn tiền/Hủy đơn",
               width_inches=6.35)


# -*- coding: utf-8 -*-

# ==============================================================================
# CHƯƠNG 2 (PHẦN B): USE CASE, HỢP ĐỒNG DỊCH VỤ, BIỂU ĐỒ TUẦN TỰ, CSDL 14 BẢNG & BẢO MẬT
# ==============================================================================

def build_chapter_2_part_b(doc):
    # --------------------------------------------------------------------------
    # 2.5. PHÂN TÍCH USE CASE & PHÂN QUYỀN TÁC NHÂN
    # --------------------------------------------------------------------------
    add_h1(doc, "2.5. Phân tích Use Case hệ thống và mô hình phân quyền tác nhân")
    add_para(doc, "Sơ đồ Use Case tổng quát của hệ thống Rạp Chiếu Phim CineGo (Hình 2.3) mô hình hóa ranh giới chức năng giữa 04 tác nhân (Khách vãng lai, Khách hàng đã đăng nhập, Nhân viên vận hành rạp và Quản trị viên hệ thống). Điểm nhấn quan trọng trong thiết kế Use Case là quan hệ <<include>> bắt buộc đối với ca sử dụng Đăng nhập xác thực cho toàn bộ các ca sử dụng nhạy cảm phía khách hàng (Chọn ghế, Đặt vé, Thanh toán, Xem vé của tôi, Gửi đánh giá) cũng như sự phân tách đặc quyền giữa Nhân viên và Quản trị viên ở phân hệ Quản trị.")

    add_figure(doc, "ch2_usecase_rbac.png",
               "Hình 2.3. Sơ đồ phân rã Use Case tổng quát và ranh giới phân quyền RBAC của hệ thống CineGo",
               width_inches=6.3)

    uc_rows = [
        ["UC-01", "Đăng ký & Đăng nhập tài khoản", "Khách vãng lai, KhachHang, NhanVien, QuanTri",
         "Xác thực thông tin đăng nhập đối chiếu mã băm PBKDF2-HMAC-SHA256 tại DichVuQuanLyNguoiDung; khởi tạo Session Cookie tách biệt theo cổng Khách hàng hoặc Quản trị."],
        ["UC-02", "Tra cứu Phim, Phòng chiếu & Lịch chiếu", "Tất cả tác nhân",
         "Truy xuất danh sách phim đang/sắp chiếu, lọc thể loại, xem thống kê sao đánh giá và lịch mở bán của 05 phòng chiếu CineGo qua DichVuQuanLyPhim và DichVuQuanLySuatChieu."],
        ["UC-03", "Chọn ghế & Tạo đơn đặt vé giữ chỗ 10 phút", "KhachHang (Đã đăng nhập)",
         "Tự động giải phóng ghế giữ quá hạn, kiểm tra ghế trống và khóa trạng thái ghế DangGiu trong 10 phút kèm tạo đơn ChoThanhToan tại DichVuDatVe."],
        ["UC-04", "Thanh toán đơn vé & Nhận Vé điện tử QR", "KhachHang (Chủ sở hữu đơn)",
         "Kiểm tra MaNguoiDung sở hữu đơn; gọi DichVuThanhToan chốt ACID DaThanhToan + ghế DaDat; gọi DichVuDatVe sinh mã QR và DichVuThongBao gửi xác nhận."],
        ["UC-05", "Xem Lịch sử vé cá nhân & Hủy đơn chờ", "KhachHang (Chủ sở hữu đơn)",
         "Chỉ truy xuất danh sách đơn vé và mã QR gắn với MaNguoiDung trong phiên hiện tại (chống IDOR); cho phép hủy đơn khi còn ở trạng thái ChoThanhToan."],
        ["UC-06", "Quản lý Danh mục Phim, Phòng & Suất chiếu", "NhanVien, QuanTri",
         "Thêm/sửa/ngừng chiếu phim, cấu hình 05 phòng chiếu, sinh lưới ghế và lập lịch suất chiếu tự động khởi tạo bảng giá ghế mở bán."],
        ["UC-07", "Quản lý Đặt vé, Thu tiền tại quầy & Hoàn vé", "NhanVien, QuanTri",
         "Theo dõi toàn bộ đơn đặt vé tại rạp, xác nhận thu tiền mặt tại quầy (tự động phát hành vé QR), hủy đơn treo hoặc hoàn tiền giao dịch."],
        ["UC-08", "Quét mã QR & Soát vé Check-in tại rạp", "NhanVien, QuanTri",
         "Tra cứu mã vé CINEGO-... tại cửa phòng chiếu, đối chiếu suất chiếu/ghế ngồi và chuyển trạng thái vé sang DaSuDung kèm thời điểm check-in."],
        ["UC-09", "Quản lý Người dùng & Cấp quyền RBAC", "QuanTri (Độc quyền)",
         "Quản lý danh sách tài khoản toàn hệ thống, cấp quyền NhanVien / QuanTri và khóa/mở khóa tài khoản (NhanVien bị chặn 403/Redirect khi truy cập)."]
    ]
    add_styled_table(doc, ["Mã UC", "Tên ca sử dụng (Use Case)", "Tác nhân thực hiện", "Mô tả luồng xử lý chính & Dịch vụ tham gia"],
                     uc_rows, col_widths=[0.7, 1.55, 1.25, 2.9],
                     caption="Bảng 2.3. Đặc tả tóm tắt các ca sử dụng (Use Cases) trọng tâm của hệ thống")

    # --------------------------------------------------------------------------
    # 2.6. THIẾT KẾ HỢP ĐỒNG DỊCH VỤ SOA & HỢP ĐỒNG NHỊ PHÂN gRPC (.proto)
    # --------------------------------------------------------------------------
    add_h1(doc, "2.6. Thiết kế Hợp đồng Dịch vụ SOA & Hợp đồng nhị phân Protocol Buffers (.proto)")
    add_para(doc, "Theo nguyên lý thiết kế số 1 của Thomas Erl — Standardized Service Contract [2], mô hình tham chiếu OASIS SOA-RM [1] và đặc tả ngôn ngữ Protocol Buffers v3 của Google [16], hệ thống CineGo chuẩn hóa hợp đồng giao tiếp ở cả hai lớp: (1) Lớp Hợp đồng Biên REST gồm 10 tiền tố tài nguyên trên CongKetNoiAPI (:5005) dành cho tầng Giao diện Web; và (2) Lớp Hợp đồng Nhị phân gRPC gồm 04 tệp .proto đặt trong thư mục /protos/ quy định chặt chẽ chữ ký hàm RPC, thứ tự thẻ số trường (Field Tag) và kiểu dữ liệu tĩnh xuyên suốt 3 ngôn ngữ C#, Python và Node.js.")

    add_figure(doc, "ch2_service_contracts.png",
               "Hình 2.4. Sơ đồ Hợp đồng Dịch vụ SOA & Bộ 04 Hợp đồng nhị phân Protocol Buffers (.proto) Bắc–Nam và Đông–Tây",
               width_inches=6.35)

    proto_rows = [
        ["1. cinego_gateway.proto\n(package cinego.gateway)",
         "CineGoServiceNode",
         "• CheckHealth(HealthCheckRequest) -> HealthCheckReply\n• InvokeOperation(GrpcOperationRequest) -> GrpcOperationReply",
         "Consumer: CongKetNoiAPI (:5005)\nProviders: Cả 6 dịch vụ (:6244, :6081, :6053, :6086, :6087, :6089)",
         "Truyền tải toàn bộ yêu cầu chuyển đổi REST-to-gRPC và thăm dò sức khỏe HTTP/2 từ Gateway tới 6 dịch vụ đa ngôn ngữ."],
        ["2. suatchieu_service.proto\n(package cinego.suatchieu)",
         "SuatChieuGrpc",
         "• KiemTraVaGiuGhe(GiuGheRequest) -> GiuGheReply\n• CapNhatTrangThaiGhe(CapNhatTrangThaiGheRequest) -> CapNhatTrangThaiGheReply\n• LayTomTatSuatChieu(SuatChieuIdRequest) -> TomTatSuatChieuReply",
         "Consumer: DichVuDatVe (C# :6086)\nProvider: DichVuQuanLySuatChieu (Python :6053)",
         "Hợp đồng gRPC Đông–Tây cho phép C# gọi trực tiếp sang Python để giải phóng ghế quá hạn, khóa ghế DangGiu 10 phút và chốt DaDat/nhả Trong."],
        ["3. datve_service.proto\n(package cinego.datve)",
         "DatVeGrpc",
         "• LayDonChoThanhToan(DonDatVeIdRequest) -> ThongTinDonThanhToanReply\n• XacNhanThanhToanVaPhatHanhVe(XacNhanThanhToanRequest) -> XacNhanThanhToanReply\n• HuyDonKhiHoanTien(HoanTienDonRequest) -> HoanTienDonReply",
         "Consumer: DichVuThanhToan (Node.js :6087)\nProvider: DichVuDatVe (C# :6086)",
         "Hợp đồng gRPC Đông–Tây cho phép Node.js gọi trực tiếp sang C# kiểm tra đơn, chốt DaThanhToan, kích hoạt sinh mã QR CINEGO-... và hủy vé khi hoàn tiền."],
        ["4. thongbao_service.proto\n(package cinego.thongbao)",
         "ThongBaoGrpc",
         "• GuiThongBaoNoiBo(GuiThongBaoRequest) -> GuiThongBaoReply",
         "Consumer: DichVuThanhToan (Node.js :6087)\nProvider: DichVuThongBao (Node.js :6089)",
         "Hợp đồng gRPC Đông–Tây đẩy thông báo xác nhận thanh toán và mã vé QR vào hộp thư khách hàng ngay khi giao dịch hoàn tất."]
    ]
    add_styled_table(doc,
                     ["Tệp Hợp đồng .proto", "Tên Service gRPC", "Các hàm từ xa (RPC Methods)", "Bên gọi (Client) & Bên cung cấp (Server)", "Mục đích nghiệp vụ"],
                     proto_rows, col_widths=[1.25, 1.05, 1.85, 1.25, 1.0],
                     caption="Bảng 2.4a. Đặc tả 04 Hợp đồng nhị phân Protocol Buffers (.proto) trong hệ thống CineGo")

    route_rows = [
        ["SC-01", "/api/nguoidung/**", "DichVuQuanLyNguoiDung", "C# .NET 8 (gRPC :6244)", "/api/QuanLyNguoiDung/**", "Xác thực PBKDF2, đăng ký, hồ sơ, quản trị vai trò RBAC."],
        ["SC-02", "/api/phim/**", "DichVuQuanLyPhim", "Python (gRPC :6081)", "/api/QuanLyPhim/**", "CRUD danh mục phim, lọc trạng thái, tìm kiếm, gán thể loại."],
        ["SC-03", "/api/danhgia/**", "DichVuQuanLyPhim", "Python (gRPC :6081)", "/api/DanhGiaPhim/**", "Gửi đánh giá 1–5 sao (upsert) và thống kê phân bố sao."],
        ["SC-04", "/api/suatchieu/**", "DichVuQuanLySuatChieu", "Python (gRPC :6053)", "/api/QuanLySuatChieu/**", "Lập lịch suất chiếu, tra cứu lịch mở bán & tự sinh ghế suất chiếu."],
        ["SC-05", "/api/phongchieu/**", "DichVuQuanLySuatChieu", "Python (gRPC :6053)", "/api/PhongChieu/**", "Quản lý 05 phòng chiếu chuẩn của Rạp CineGo & sinh lưới ghế."],
        ["SC-06", "/api/ghe/**", "DichVuQuanLySuatChieu", "Python (gRPC :6053)", "/api/QuanLyGhe/**", "Truy vấn sơ đồ ghế suất chiếu & tự nhả ghế giữ quá hạn 10 phút."],
        ["SC-07", "/api/datve/**", "DichVuDatVe", "C# .NET 8 (gRPC :6086)", "/api/DatVe/**", "Tạo đơn đặt vé (gọi gRPC sang Python :6053 giữ ghế 10p), hủy đơn."],
        ["SC-08", "/api/vedientu/**", "DichVuDatVe", "C# .NET 8 (gRPC :6086)", "/api/VeDienTu/**", "Phát hành vé điện tử QR, tra cứu mã QR và soát vé check-in."],
        ["SC-09", "/api/thanhtoan/**", "DichVuThanhToan", "Node.js (gRPC :6087)", "/api/ThanhToan/**", "Thanh toán & điều phối gRPC sang C# (:6086) + Node (:6089), hoàn tiền."],
        ["SC-10", "/api/thongbao/**", "DichVuThongBao", "Node.js (gRPC :6089)", "/api/ThongBao/**", "Gửi thông báo hộp thư qua gRPC, phát sóng khuyến mãi, đếm chưa đọc."]
    ]
    add_styled_table(doc,
                     ["Mã HĐ", "Tiền tố trên Gateway (:5005)", "Dịch vụ đích (Provider)", "Ngôn ngữ & Cổng gRPC", "Đường dẫn nghiệp vụ đích", "Phạm vi năng lực cam kết"],
                     route_rows, col_widths=[0.62, 1.35, 1.32, 1.18, 1.25, 1.68],
                     caption="Bảng 2.4b. Bảng ánh xạ 10 Hợp đồng định tuyến REST-to-gRPC trên Cổng kết nối CongKetNoiAPI")

    add_para(doc, "Bảng 2.5 đặc tả chi tiết lược đồ Hợp đồng bản tin JSON (Request Payload, Response Payload, Mã HTTP và Tiền/Hậu điều kiện) của các phép toán dịch vụ tiêu biểu nhất trong hệ thống:")

    contract_spec_rows = [
        ["POST\n/api/nguoidung/dang-nhap\n(C# .NET 8)",
         "{ \"email\": \"khach1@gmail.com\",\n  \"matKhau\": \"123456\" }",
         "200 OK:\n{ \"thanhCong\": true,\n  \"nguoiDung\": { \"maNguoiDung\": 3,\n    \"hoTen\": \"...\", \"vaiTro\": \"KhachHang\" } }\n(401 nếu sai mật khẩu/bị khóa)",
         "Tiền ĐK: Tài khoản TrangThai = true.\nHậu ĐK: Xác thực PBKDF2 hằng thời gian thành công; tuyệt đối không trả về MatKhauHash."],
        ["GET\n/api/ghe/suat-chieu/{id}\n(Python FastAPI)",
         "Path Param: id (int - Mã suất chiếu)",
         "200 OK:\n[ { \"maGheSuatChieu\": 105,\n    \"hangGhe\": \"C\", \"soGhe\": 5,\n    \"loaiGhe\": \"VIP\", \"giaVe\": 105000,\n    \"trangThai\": \"Trong\" }, ... ]",
         "Tiền ĐK: Suất chiếu tồn tại.\nHậu ĐK: Mọi ghế DangGiu có ThoiGianHetHan < Now tự động được cập nhật về 'Trong' trước khi trả JSON."],
        ["POST\n/api/datve/tao-don\n(C# .NET 8)",
         "{ \"maNguoiDung\": 3,\n  \"maSuatChieu\": 12,\n  \"danhSachMaGheSuatChieu\": [105, 106] }",
         "201 Created:\n{ \"maDatVe\": 7, \"tongTien\": 210000,\n  \"trangThai\": \"ChoThanhToan\",\n  \"chiTietDatVes\": [...] }\n(400 nếu có ghế đã bị giữ/đặt)",
         "Tiền ĐK: Người dùng đã đăng nhập; 100% ghế chọn có TrangThai = 'Trong'.\nHậu ĐK: Tạo DatVe + ChiTietDatVe; đổi ghế sang 'DangGiu' trong 10 phút."],
        ["POST\n/api/thanhtoan/tao-giao-dich\n(Node.js Express)",
         "{ \"maDatVe\": 7,\n  \"phuongThuc\": \"VNPAY\" }",
         "201 Created:\n{ \"maThanhToan\": 6, \"maDatVe\": 7,\n  \"maGiaoDich\": \"CINEGO-PAY-...\",\n  \"soTien\": 210000,\n  \"trangThai\": \"ThanhCong\" }",
         "Tiền ĐK: Đơn vé hợp lệ (chưa hủy/hết hạn).\nHậu ĐK (ACID Transaction): Ghi ThanhToan + cập nhật DatVe='DaThanhToan' + chốt ghế='DaDat'."],
        ["POST\n/api/vedientu/phat-hanh/{maDatVe}\n(C# .NET 8)",
         "Path Param: maDatVe (int)",
         "200 OK:\n[ { \"maVe\": 11, \"maDatVe\": 7,\n    \"maQR\": \"CINEGO-7-105-...\",\n    \"viTriGhe\": \"C5\",\n    \"trangThai\": \"ChuaSuDung\" } ]",
         "Tiền ĐK: Đơn vé đã tồn tại.\nHậu ĐK (Idempotent): Sinh đúng 01 mã QR duy nhất cho mỗi ghế trong đơn nếu chưa phát hành."],
        ["PUT\n/api/vedientu/soat-ve/{maQR}\n(C# .NET 8)",
         "Path Param: maQR (string)",
         "200 OK:\n{ \"message\": \"Soát vé thành công!...\",\n  \"ve\": { \"trangThai\": \"DaSuDung\",\n    \"thoiGianSuDung\": \"2026-...\" } }\n(400 nếu vé đã quét hoặc đã hủy)",
         "Tiền ĐK: Vé tồn tại và có TrangThai = 'ChuaSuDung'.\nHậu ĐK: Đổi trạng thái sang 'DaSuDung' và đóng dấu ThoiGianSuDung chống quét lại."],
        ["POST\n/api/danhgia\n(Python FastAPI)",
         "{ \"maPhim\": 1, \"maNguoiDung\": 3,\n  \"soSao\": 5,\n  \"binhLuan\": \"Phim rất hay!\" }",
         "201 Created / 200 OK:\n{ \"maDanhGia\": 15, \"soSao\": 5,\n  \"updated\": false }",
         "Tiền ĐK: 1 <= soSao <= 5.\nHậu ĐK (Upsert): Thêm mới hoặc cập nhật đánh giá hiện có của cặp (MaPhim, MaNguoiDung)."],
        ["GET\n/api/aggregation/datve/{id}\n(Gateway Aggregator)",
         "Path Param: id (int - Mã đơn đặt vé)",
         "200 OK:\n{ \"donDatVe\": {...},\n  \"veDienTu\": [...],\n  \"thanhToan\": {...},\n  \"thoiGianTongHop\": \"...\" }",
         "Hậu ĐK: Gọi song song C# DichVuDatVe (:5086) và Node.js DichVuThanhToan (:5087) bằng Task.WhenAll trả về gói JSON hợp nhất."]
    ]
    add_styled_table(doc,
                     ["Phương thức & Endpoint", "Hợp đồng JSON Đầu vào (Request)", "Hợp đồng JSON Đầu ra & Mã HTTP", "Tiền điều kiện & Hậu điều kiện (Pre/Post)"],
                     contract_spec_rows, col_widths=[1.35, 1.5, 1.85, 1.7],
                     caption="Bảng 2.5. Đặc tả chi tiết Hợp đồng Dịch vụ (Service Contract Specifications) của các API cốt lõi")

    # --------------------------------------------------------------------------
    # 2.7. THIẾT KẾ BIỂU ĐỒ TUẦN TỰ (SEQUENCE DIAGRAMS)
    # --------------------------------------------------------------------------
    add_h1(doc, "2.7. Thiết kế Biểu đồ Tuần tự giao tiếp gRPC đa ngôn ngữ (Sequence Diagrams)")
    add_h2(doc, "2.7.1. Biểu đồ tuần tự luồng Đặt vé, Giữ ghế, Thanh toán & Xuất vé QR qua gRPC xuyên 3 ngôn ngữ")
    add_para(doc, "Biểu đồ tuần tự tại Hình 2.5 mô tả chi tiết 17 bước thông điệp theo thời gian thực xuyên qua cả 03 nền tảng ngôn ngữ (C# .NET 8, Python FastAPI/grpc.aio và Node.js @grpc/grpc-js), kết hợp chuyển đổi REST-to-gRPC ở Cổng CongKetNoiAPI (:5005) và các cuộc gọi gRPC Đông–Tây trực tiếp giữa các dịch vụ:")
    add_bullet(doc, "Bước 1–4 — Đăng nhập & Tải sơ đồ ghế qua gRPC Bắc–Nam: ",
               "Khách hàng gửi thông tin đăng nhập từ GiaoDienKhachHang (:5254) tới CongKetNoiAPI (:5005) -> Gateway gọi gRPC sang C# DichVuQuanLyNguoiDung (:6244) xác thực PBKDF2. Tiếp đó, yêu cầu mở sơ đồ ghế được Gateway chuyển qua gRPC sang Python DichVuQuanLySuatChieu (:6053) để tự nhả ghế quá hạn và trả trạng thái ghế thời gian thực.")
    add_bullet(doc, "Bước 5–9 — Đặt vé & Gọi gRPC Đông–Tây từ C# sang Python khóa ghế 10 phút: ",
               "Khách xác nhận chọn ghế -> Gateway gọi gRPC InvokeOperation sang C# DichVuDatVe (:6086) -> Ngay lập tức C# gọi hàm gRPC Đông–Tây SuatChieuGrpc.KiemTraVaGiuGhe sang Python (:6053). Dịch vụ Python khóa các ghế sang DangGiu trong 10 phút và trả mảng giá vé nhị phân GiuGheReply để C# lưu đơn ChoThanhToan.")
    add_bullet(doc, "Bước 10–17 — Thanh toán & Chuỗi gọi gRPC Đông–Tây từ Node.js -> C# -> Python + Node.js: ",
               "Khách xác nhận thanh toán -> Gateway gọi gRPC sang Node.js DichVuThanhToan (:6087). Tại đây Node.js thực hiện chuỗi 3 cuộc gọi gRPC Đông–Tây: (1) Gọi DatVeGrpc.LayDonChoThanhToan sang C# (:6086) kiểm chứng đơn; (2) Sau khi ghi bảng ThanhToan, gọi DatVeGrpc.XacNhanThanhToanVaPhatHanhVe sang C# (:6086) — bên trong C# đổi đơn sang DaThanhToan, gọi tiếp gRPC SuatChieuGrpc.CapNhatTrangThaiGhe('DaDat') sang Python (:6053) khóa cứng ghế và sinh mã QR CINEGO-... trả về cho Node.js; (3) Node.js gọi ThongBaoGrpc.GuiThongBaoNoiBo sang DichVuThongBao (:6089) tự động đẩy thông báo vào hộp thư khách hàng.")

    add_figure(doc, "ch2_sequence_polyglot.png",
               "Hình 2.5. Biểu đồ tuần tự giao tiếp gRPC đa ngôn ngữ (C# .NET 8 ↔ Python grpc.aio ↔ Node.js @grpc/grpc-js) trong luồng Đặt vé, Thanh toán và Xuất vé QR",
               width_inches=6.35)

    add_h2(doc, "2.7.2. Biểu đồ tuần tự luồng Xác thực RBAC Quản trị, Thu tiền tại quầy và Soát vé QR")
    add_para(doc, "Biểu đồ tuần tự tại Hình 2.6 mô tả cơ chế kiểm soát truy cập nghiêm ngặt ở cổng Quản trị GiaoDienQuanTri (Port 5074) và nghiệp vụ vận hành tại rạp: Mọi yêu cầu HTTP tới trang quản trị đều đi qua bộ lọc AdminRoleAuthFilter; nếu người dùng chưa đăng nhập hoặc cố tình dùng tài khoản KhachHang đăng nhập, hệ thống lập tức từ chối và xóa phiên. Khi đăng nhập hợp lệ với vai trò NhanVien hoặc QuanTri, nhân viên có thể xác nhận thu tiền mặt tại quầy cho đơn chờ (kích hoạt chuỗi dịch vụ Node.js Thanh toán -> C# Phát hành QR -> Node.js Thông báo) và thực hiện quét mã QR check-in vé tại cửa phòng chiếu.")

    add_figure(doc, "ch2_sequence_admin_rbac_qr.png",
               "Hình 2.6. Biểu đồ tuần tự kiểm tra phân quyền RBAC Quản trị, xác nhận thu tiền tại quầy và quét mã QR soát vé tại cửa phòng chiếu",
               width_inches=6.35)

    # --------------------------------------------------------------------------
    # 2.8. THIẾT KẾ CƠ SỞ DỮ LIỆU CHUẨN HÓA 14 BẢNG (3NF / BCNF)
    # --------------------------------------------------------------------------
    add_h1(doc, "2.8. Thiết kế Cơ sở dữ liệu chuẩn hóa 3NF/BCNF (CSDL_DatVeXemPhim — 14 Bảng)")
    add_para(doc, "Theo lý thuyết Mô hình Dữ liệu Quan hệ của E. F. Codd và các quy tắc chuẩn hóa lược đồ quan hệ (Third Normal Form — 3NF và Boyce-Codd Normal Form — BCNF) được hệ thống hóa bởi Silberschatz, Korth và Sudarshan [9], một thiết kế cơ sở dữ liệu tối ưu phải triệt tiêu sự dư thừa dữ liệu (Data Redundancy) và ngăn chặn các dị thường cập nhật/chèn/xóa (Update, Insertion & Deletion Anomalies) bằng cách đảm bảo mọi thuộc tính không khóa phụ thuộc hàm đầy đủ và trực tiếp vào khóa chính, không tồn tại phụ thuộc bắc cầu dư thừa.")

    add_para(doc, "Trong phiên bản thiết kế cũ trước khi tái quy hoạch, cơ sở dữ liệu tồn tại bảng RapChieu và cột khóa ngoại MaRap trong bảng PhongChieu trong khi bài toán thực tế chỉ triển khai cho duy nhất một tổ hợp Rạp Chiếu Phim CineGo (MaRap luôn mang hằng số cố định bằng 1 ở mọi dòng dữ liệu, kèm theo 4 bảng mẫu học phần sinh viên không thuộc miền nghiệp vụ). Áp dụng nguyên lý chuẩn hóa và tối giản lược đồ theo đúng miền bài toán (Domain Alignment), hệ thống đã xóa bỏ hoàn toàn bảng RapChieu, gỡ bỏ cột MaRap khỏi PhongChieu và dọn sạch các bảng ngoại lai, giữ lại đúng 14 bảng chuẩn hóa 3NF/BCNF tinh gọn, chặt chẽ với đầy đủ khóa chính (PK), khóa ngoại (FK), ràng buộc duy nhất (UNIQUE) và miền giá trị (CHECK):", bold_prefix="Quyết định chuẩn hóa loại bỏ dữ liệu dư thừa: ")

    add_reference_box(doc, "Cơ sở lý thuyết Mô hình Quan hệ & Chuẩn hóa Cơ sở dữ liệu (3NF / BCNF)", [
        "[9] E. F. Codd, \"A Relational Model of Data for Large Shared Data Banks\", Communications of the ACM, Vol. 13, No. 6, pp. 377–387, June 1970; và Abraham Silberschatz, Henry F. Korth, S. Sudarshan, \"Database System Concepts\", 7th Edition, McGraw-Hill Education, ISBN: 978-0078022159, Chapter 7 (Relational Database Design: Functional Dependencies, 3NF & BCNF Normalization), 2019."
    ])

    add_figure(doc, "ch2_erd_14_tables.png",
               "Hình 2.7. Sơ đồ quan hệ thực thể (ERD) 14 bảng chuẩn hóa 3NF/BCNF của cơ sở dữ liệu CSDL_DatVeXemPhim",
               width_inches=6.35)

    schema_rows = [
        ["1. NguoiDung", "MaNguoiDung (INT IDENTITY)", "UQ(Email), CK(VaiTro IN ('KhachHang','NhanVien','QuanTri'))", "HoTen, Email, MatKhauHash (PBKDF2), SoDienThoai, VaiTro, NgayTao, TrangThai", "DichVuQuanLyNguoiDung (C#)"],
        ["2. TheLoai", "MaTheLoai (INT IDENTITY)", "UQ(TenTheLoai)", "TenTheLoai, MoTa", "DichVuQuanLyPhim (Python)"],
        ["3. Phim", "MaPhim (INT IDENTITY)", "CK(ThoiLuong > 0), CK(TrangThai IN ('DangChieu','SapChieu','NgungChieu'))", "TenPhim, MoTa, DaoDien, DienVien, ThoiLuong, NgayKhoiChieu, NgayKetThuc, DuongDanAnh, TrailerUrl, NgonNgu, GioiHanTuoi, TrangThai", "DichVuQuanLyPhim (Python)"],
        ["4. Phim_TheLoai", "(MaPhim, MaTheLoai)", "FK -> Phim(ON DELETE CASCADE), FK -> TheLoai(ON DELETE CASCADE)", "Bảng trung gian ánh xạ quan hệ N-N giữa Phim và Thể loại.", "DichVuQuanLyPhim (Python)"],
        ["5. DanhGiaPhim", "MaDanhGia (INT IDENTITY)", "FK -> Phim, FK -> NguoiDung, UQ(MaPhim, MaNguoiDung), CK(SoSao BETWEEN 1 AND 5)", "MaPhim, MaNguoiDung, SoSao, BinhLuan, NgayDanhGia", "DichVuQuanLyPhim (Python)"],
        ["6. PhongChieu", "MaPhong (INT IDENTITY)", "UQ(TenPhong), CK(SoLuongGhe > 0)", "TenPhong (5 phòng chiếu Rạp CineGo), SoLuongGhe, LoaiPhong, SoHangGhe, SoCotGhe, TrangThai (Không còn MaRap)", "DichVuQuanLySuatChieu (Python)"],
        ["7. GheNgoi", "MaGhe (INT IDENTITY)", "FK -> PhongChieu(CASCADE), UQ(MaPhong, HangGhe, SoGhe), CK(LoaiGhe IN ('Thuong','VIP','Doi'))", "MaPhong, HangGhe, SoGhe, LoaiGhe, TrangThai (152 ghế phủ 100% cả 5 phòng)", "DichVuQuanLySuatChieu (Python)"],
        ["8. SuatChieu", "MaSuatChieu (INT IDENTITY)", "FK -> Phim, FK -> PhongChieu, CK(GiaVeCoBan >= 0), CK(TrangThai IN ('DangMoBan','DaChieu','DaHuy'))", "MaPhim, MaPhong, NgayChieu, GioBatDau, GioKetThuc, GiaVeCoBan, TrangThai", "DichVuQuanLySuatChieu (Python)"],
        ["9. GheSuatChieu", "MaGheSuatChieu (INT IDENTITY)", "FK -> SuatChieu(CASCADE), FK -> GheNgoi, UQ(MaSuatChieu, MaGhe), CK(TrangThai IN ('Trong','DangGiu','DaDat'))", "MaSuatChieu, MaGhe, TrangThai, GiaVe, ThoiGianHetHan (Mốc hết hạn giữ chỗ 10 phút)", "DichVuQuanLySuatChieu & DatVe & ThanhToan"],
        ["10. DatVe", "MaDatVe (INT IDENTITY)", "FK -> NguoiDung, FK -> SuatChieu, CK(TrangThai IN ('ChoThanhToan','DaThanhToan','DaHuy','HetHan'))", "MaNguoiDung, MaSuatChieu, NgayDat, TongTien (DECIMAL 18,2), TrangThai", "DichVuDatVe (C#) & ThanhToan (Node.js)"],
        ["11. ChiTietDatVe", "MaChiTiet (INT IDENTITY)", "FK -> DatVe(CASCADE), FK -> GheSuatChieu", "MaDatVe, MaGheSuatChieu, DonGia (DECIMAL 18,2)", "DichVuDatVe (C#)"],
        ["12. ThanhToan", "MaThanhToan (INT IDENTITY)", "FK -> DatVe, CK(TrangThai IN ('ChoXuLy','ThanhCong','ThatBai','HoanTien'))", "MaDatVe, PhuongThuc, MaGiaoDich, SoTien, NgayThanhToan, TrangThai", "DichVuThanhToan (Node.js)"],
        ["13. VeDienTu", "MaVe (INT IDENTITY)", "FK -> DatVe, FK -> GheSuatChieu, UQ(MaQR), CK(TrangThai IN ('ChuaSuDung','DaSuDung','DaHuy'))", "MaDatVe, MaGheSuatChieu, MaQR (CINEGO-...), NgayPhatHanh, ThoiGianSuDung, TrangThai", "DichVuDatVe (C#)"],
        ["14. ThongBao", "MaThongBao (INT IDENTITY)", "FK -> NguoiDung(ON DELETE CASCADE)", "MaNguoiDung, TieuDe, NoiDung, DaDoc (BIT), NgayTao", "DichVuThongBao (Node.js)"]
    ]
    add_styled_table(doc,
                     ["Bảng dữ liệu", "Khóa chính (PK)", "Khóa ngoại & Ràng buộc toàn vẹn", "Các thuộc tính chính", "Dịch vụ chịu trách nhiệm"],
                     schema_rows, col_widths=[1.05, 1.15, 1.65, 1.55, 1.0],
                     caption="Bảng 2.6. Đặc tả cấu trúc toàn bộ 14 bảng chuẩn hóa trong CSDL_DatVeXemPhim")

    # --------------------------------------------------------------------------
    # 2.9. THIẾT KẾ BẢO MẬT: PBKDF2, CHỐNG IDOR & PHÂN QUYỀN RBAC
    # --------------------------------------------------------------------------
    add_h1(doc, "2.9. Thiết kế cơ chế Bảo mật, Cô lập dữ liệu vé cá nhân và Phân quyền RBAC")
    add_h2(doc, "2.9.1. Lưu trữ mật khẩu an toàn với thuật toán dẫn xuất khóa PBKDF2-HMAC-SHA256")
    add_para(doc, "Tuân thủ nghiêm ngặt Hướng dẫn Định danh Số Quốc gia Hoa Kỳ NIST Special Publication 800-63B (Mục 5.1.1.2 — Memorized Secret Verifiers) [7], đặc tả mật mã học IETF RFC 8018 (PKCS #5 v2.1) và khuyến nghị của OWASP Password Storage Cheat Sheet [7], hệ thống tuyệt đối không lưu mật khẩu dạng văn bản thuần (Plaintext) hay các hàm băm nhanh dễ bị dò bảng cầu vồng (MD5/SHA1 không muối). Khi người dùng đăng ký hoặc đổi mật khẩu, DichVuQuanLyNguoiDung thực hiện:")
    add_bullet(doc, "Sinh muối ngẫu nhiên mật mã học (Cryptographic Random Salt): ",
               "Sử dụng RandomNumberGenerator.GetBytes(16) tạo mảng Salt 128-bit (16 byte) duy nhất cho từng tài khoản, đảm bảo hai người dùng đặt trùng mật khẩu vẫn cho ra hai chuỗi băm hoàn toàn khác nhau.")
    add_bullet(doc, "Dẫn xuất khóa kéo dài (Key Stretching 100.000 Iterations): ",
               "Áp dụng hàm Rfc2898DeriveBytes.Pbkdf2 với hàm giả ngẫu nhiên HMAC-SHA256 lặp 100.000 vòng để xuất khóa 256-bit (32 byte), làm tăng chi phí tính toán chống lại tấn công vét cạn bằng GPU (Brute-force Attack).")
    add_bullet(doc, "So sánh hằng thời gian (Constant-Time Verification): ",
               "Khi xác thực đăng nhập, hệ thống dùng CryptographicOperations.FixedTimeEquals(actualKey, expectedKey) để thời gian so sánh byte luôn không đổi, triệt tiêu lỗ hổng tấn công đo thời gian phản hồi (Timing Side-Channel Attack).")

    add_h2(doc, "2.9.2. Xác thực JWT, Phân quyền RBAC & Chống IDOR ở cả tầng Giao diện lẫn tầng API Gateway")
    add_para(doc, "Theo mô hình Kiểm soát Truy cập Dựa trên Vai trò chuẩn ANSI/NIST RBAC (INCITS 359-2004, Ferraiolo & Sandhu et al. [8]) và tài liệu OWASP IDOR Prevention Cheat Sheet [8], hệ thống áp dụng phòng vệ đa lớp tại cả Giao diện Web và Cổng kết nối CongKetNoiAPI:")
    add_bullet(doc, "1. Xác thực JWT HS256 & Phân quyền RBAC ngay tại API Gateway (ReverseProxyController + JwtValidator): ",
               "DichVuQuanLyNguoiDung phát hành JWT Bearer Token (ký HMAC-SHA256, thời hạn 8 giờ, chứa userId, email, role) ngay khi đăng nhập/đăng ký. Mọi API bảo vệ tại CongKetNoiAPI (Port 5005) đều kiểm tra chữ ký JWT; các API không có Token nhận HTTP 401 (errorType: AuthenticationError). Tài khoản KhachHang gọi API quản trị (/api/datve toàn hệ thống, /api/phim POST/PUT/DELETE, /api/thanhtoan/{id}/hoan-tien, /api/vedientu/soat-ve) bị chặn HTTP 403; tài khoản NhanVien vận hành được quản lý đặt vé và soát QR nhưng bị chặn HTTP 403 đối với /api/nguoidung (chỉ QuanTri được cấp quyền).")
    add_bullet(doc, "2. Chống lỗ hổng IDOR ở mức API Gateway lẫn Web Consumer: ",
               "Đối với mọi API cá nhân (/api/datve/{id}, /api/datve/nguoidung/{uid}, /api/thanhtoan/tao-giao-dich, /api/thongbao/nguoidung/{uid}, /api/aggregation/datve/{id}), Gateway đối chiếu trực tiếp JWT UserId với chủ sở hữu đơn đặt vé thông qua DatVeGrpc.LayDonChoThanhToan. Nếu Khách hàng B cố tình gọi API tới dữ liệu của Khách hàng A, Gateway lập tức từ chối với HTTP 403 AuthorizationError.")
    add_bullet(doc, "3. Tách biệt Cookie phiên và Bộ lọc Quản trị (AdminRoleAuthFilter): ",
               "GiaoDienKhachHang (.CineGo.Customer.Session) và GiaoDienQuanTri (.CineGo.Admin.Session) lưu JWT vào Session riêng biệt và tự động gắn vào header Authorization: Bearer qua DelegatingHandler (GatewayAuthHeaderHandler).")

    add_h2(doc, "2.9.3. Thiết kế Quy tắc nghiệp vụ, Máy trạng thái, Xử lý lỗi, Idempotency & Truy vết Correlation ID")
    add_bullet(doc, "1. Máy trạng thái đơn đặt vé chặt chẽ (DichVuDatVe): ",
               "Chỉ cho phép các chuyển đổi hợp lệ: ChoThanhToan -> DaThanhToan | DaHuy | HetHan; và DaThanhToan -> DaHuy (hoàn tiền). DaHuy và HetHan là trạng thái kết thúc (terminal); mọi cố gắng chuyển trạng thái trái phép (như DaHuy -> DaThanhToan hoặc xuất vé QR khi đơn chưa DaThanhToan) đều bị từ chối với HTTP 409 INVALID_STATE_TRANSITION. Đồng thời ràng buộc số ghế mỗi đơn từ 1 đến 8 ghế, giá vé > 0, phương thức thanh toán hợp lệ và cấm hoàn tiền 2 lần.")
    add_bullet(doc, "2. Giới hạn thời gian chờ (Timeout), Retry có điều kiện & Phân biệt lỗi rõ ràng: ",
               "CongKetNoiAPI áp đặt Deadline 8 giây (GET) / 15 giây (POST/PUT) và gRPC liên dịch vụ dùng Deadline 6–8 giây. Cơ chế Bounded Conditional Retry (tối đa 2 lần, backoff 200ms -> 500ms) CHỈ kích hoạt với lỗi mạng/timeout tạm thời (gRPC UNAVAILABLE / DEADLINE_EXCEEDED) và CHỈ khi thao tác là GET an toàn hoặc POST có đính kèm X-Idempotency-Key. Lỗi nghiệp vụ 4xx gắn errorType = BusinessError, retryable = false (không retry); lỗi kết nối/quá giờ trả HTTP 503/504 với errorType = ConnectionError / TimeoutError, retryable = true.")
    add_bullet(doc, "3. Chống xử lý trùng (Idempotency Store) & Nhật ký truy vết Correlation ID: ",
               "Header X-Idempotency-Key giúp lưu đệm kết quả 200/201 trong 15 phút tại Gateway và DichVuThanhToan (trả X-Idempotency-Replayed: true khi gửi lại). GatewayLoggingMiddleware sinh hoặc kế thừa mã X-Correlation-Id truyền xuyên qua trường correlation_id trong các gói Protobuf tới toàn bộ dịch vụ C#, Python, Node.js và lưu vết vào TraceLogStore (tra cứu tại GET /api/gateway/traces/{correlationId}).")

    add_h2(doc, "2.9.4. Giải quyết 4 tình huống đặc thù & Xử lý trạng thái chưa rõ khi chậm phản hồi")
    add_bullet(doc, "1. Yêu cầu đồng thời tranh ghế cuối (Concurrency Lock): ",
               "DichVuQuanLySuatChieu (app.py) áp dụng giao dịch cô lập với khóa bi quan mức dòng SQL Server WITH (UPDLOCK, ROWLOCK, HOLDLOCK) và câu lệnh cập nhật nguyên tử có điều kiện WHERE TrangThai = N'Trong' kết hợp kiểm tra cur.rowcount == len(seat_ids). Khi nhiều khách hàng cùng đặt đồng thời 1 ghế cuối cùng, đúng 1 yêu cầu thắng và các yêu cầu còn lại bị từ chối sạch (HTTP 400 BusinessError).")
    add_bullet(doc, "2. Yêu cầu lặp (Idempotency Replay): ",
               "Gửi lại cùng yêu cầu đặt vé hoặc thanh toán với header X-Idempotency-Key không sinh đơn mới, không thu tiền lần hai và không đẩy trùng thông báo hộp thư.")
    add_bullet(doc, "3. Lỗi giữa quy trình & Xử lý bù tự động (Saga Compensation): ",
               "Trong DichVuDatVe (DatVeService.cs), nếu lưu đơn SQL thất bại sau khi đã giữ ghế bên Python, dịch vụ tự động gọi gRPC CapNhatTrangThaiGhe('Trong') để hoàn tác ghế. Trong DichVuThanhToan (server.js), nếu bước xác nhận vé thất bại sau khi đã khởi tạo ThanhToan ở trạng thái ChoXuLy, hệ thống tự động bù giao dịch về ThatBai (HTTP 422 MidProcessCompensation) mà không làm sai lệch trạng thái đơn đặt vé.")
    add_bullet(doc, "4. Hủy, gia hạn & hoàn tiền theo điều kiện trạng thái: ",
               "API gia hạn giữ ghế (POST /api/datve/{id}/gia-han) chỉ cho phép gia hạn +5 phút khi đơn đang ở trạng thái ChoThanhToan (chặn 409 CANNOT_EXTEND_ORDER nếu đã thanh toán hoặc đã hủy). Hủy đơn và hoàn tiền (chặn hoàn tiền lặp 409) đều gọi gRPC giải phóng ghế về trạng thái Trong.")
    add_bullet(doc, "5. Chậm phản hồi & Tra cứu / Đối soát trạng thái chưa rõ (Uncertain Outcome Reconciliation): ",
               "Vì chậm phản hồi (DEADLINE_EXCEEDED / Slow Timeout) chưa đủ để kết luận thao tác chưa thực hiện, DichVuThanhToan lưu trước bản ghi ở trạng thái ChoXuLy. Khi phản hồi bị chậm hoặc gián đoạn giữa chừng sau bước xác nhận downstream, dịch vụ giữ nguyên trạng thái ChoXuLy và trả HTTP 202 (UncertainOutcome). Khách hàng/hệ thống phải tra cứu qua GET /api/thanhtoan/tra-cuu hoặc gọi POST /api/thanhtoan/doi-soat/{maDatVe} để đối chiếu trạng thái thực tế tại DichVuDatVe: nếu đơn đã thực sự DaThanhToan thì đồng bộ ThanhToan -> ThanhCong và trả lại mã QR mà không thu tiền trùng; ngược lại mới bù về ThatBai.")

    add_reference_box(doc, "Tiêu chuẩn Bảo mật Mật khẩu (NIST / RFC / OWASP), Phân quyền RBAC & Chống IDOR", [
        "[7] Paul A. Grassi et al., \"NIST Special Publication 800-63B: Digital Identity Guidelines — Authentication and Lifecycle Management\", Section 5.1.1.2 (Memorized Secret Verifiers: Salted PBKDF2), National Institute of Standards and Technology, June 2017 (https://pages.nist.gov/800-63-3/sp800-63b.html); IETF RFC 8018 \"PKCS #5: Password-Based Cryptography Specification Version 2.1\" (https://datatracker.ietf.org/doc/html/rfc8018); & OWASP Foundation, \"Password Storage Cheat Sheet\" (https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html).",
        "[8] David F. Ferraiolo, Ravi Sandhu, Serban Gavrila, D. Richard Kuhn, Ramaswamy Chandramouli, \"Proposed NIST Standard for Role-Based Access Control\" (tiền thân chuẩn ANSI INCITS 359-2004), ACM Transactions on Information and System Security (TISSEC), Vol. 4, No. 3, pp. 224–274, Aug 2001 (https://csrc.nist.gov/projects/role-based-access-control); & OWASP Foundation, \"Insecure Direct Object Reference Prevention Cheat Sheet\" (https://cheatsheetseries.owasp.org/cheatsheets/Insecure_Direct_Object_Reference_Prevention_Cheat_Sheet.html)."
    ])


# -*- coding: utf-8 -*-

# ==============================================================================
# CHƯƠNG 3: CÀI ĐẶT VÀ KIỂM THỬ HỆ THỐNG (POLYGLOT SOA + gRPC HTTP/2) + TÀI LIỆU THAM KHẢO
# ==============================================================================

def build_chapter_3(doc):
    add_chapter_title(doc, "Chương 3", "Cài Đặt Và Kiểm Thử Hệ Thống")

    # --------------------------------------------------------------------------
    # 3.1. MÔI TRƯỜNG CÀI ĐẶT & CẤU TRÚC THƯ MỤC DỰ ÁN
    # --------------------------------------------------------------------------
    add_h1(doc, "3.1. Môi trường cài đặt, công nghệ gRPC đa ngôn ngữ và cấu trúc thư mục dự án")
    add_para(doc, "Hệ thống Đặt Vé Xem Phim Rạp CineGo được cài đặt và kiểm chứng tương thích song song trên cả hai chế độ vận hành: (1) Chế độ thực thi trực tiếp trên hệ điều hành chủ (Native Host Execution qua kịch bản ChayHeThong.bat / ChayHeThong.ps1) và (2) Chế độ đóng gói Container hóa hoàn chỉnh (Dockerized Execution qua kịch bản ChayDocker.bat và tệp điều phối docker-compose.yml gồm 11 Containers).")

    env_rows = [
        ["Hệ điều hành & Hạ tầng Container", "Windows 10/11 Pro 64-bit • Docker Engine v27+ & Docker Compose v2 (Linux Containers)"],
        ["Nền tảng ngôn ngữ số 1 (C# + gRPC)", ".NET SDK 8.0 LTS • ASP.NET Core 8.0 • Grpc.AspNetCore 2.65 • Grpc.Net.Client 2.65 • Google.Protobuf 3.27 • EF Core 8"],
        ["Nền tảng ngôn ngữ số 2 (Python + gRPC)", "Python 3.12 / 3.13 • FastAPI + Uvicorn ASGI • grpcio & grpcio-tools (grpc.aio Async Server) • pyodbc (ODBC 17/18)"],
        ["Nền tảng ngôn ngữ số 3 (Node.js + gRPC)", "Node.js 20/22/24 • Express.js 4.21 • @grpc/grpc-js 1.11 & @grpc/proto-loader 0.7 • node-mssql 11.0 (Tedious TDS)"],
        ["Hệ quản trị Cơ sở dữ liệu", "Microsoft SQL Server 2022 Developer / Express Edition (Database: CSDL_DatVeXemPhim — 14 bảng chuẩn hóa 3NF/BCNF)"],
        ["Chuẩn giao tiếp & Bảo mật", "gRPC HTTP/2 (h2c, RFC 9113) + Protocol Buffers v3 (.proto) • Edge REST/JSON • PBKDF2-HMAC-SHA256 (100k vòng) • RBAC"],
        ["Công cụ kiểm thử & Giám sát", "Gateway gRPC Health Monitor (/api/gateway/health) • Header X-CineGo-Transport • Python httpx E2E Test Suite"]
    ]
    add_styled_table(doc, ["Hạng mục kỹ thuật", "Phiên bản & Công nghệ cài đặt thực tế"], env_rows,
                     col_widths=[2.1, 4.3], caption="Bảng 3.1. Đặc tả môi trường công nghệ cài đặt hệ thống Rạp Chiếu Phim CineGo (Polyglot gRPC)")

    tree_code = """He_Thong_Dat_Ve_Xem_Phim/
├── protos/                        # Bộ 04 Hợp đồng Protocol Buffers (syntax = "proto3") dùng chung toàn hệ thống
│   ├── cinego_gateway.proto       # Hợp đồng Bắc-Nam: CineGoServiceNode (CheckHealth, InvokeOperation)
│   ├── suatchieu_service.proto    # Hợp đồng Đông-Tây: SuatChieuGrpc (KiemTraVaGiuGhe, CapNhatTrangThaiGhe)
│   ├── datve_service.proto        # Hợp đồng Đông-Tây: DatVeGrpc (LayDonChoThanhToan, XacNhanThanhToanVaPhatHanhVe)
│   └── thongbao_service.proto     # Hợp đồng Đông-Tây: ThongBaoGrpc (GuiThongBaoNoiBo)
├── CongKetNoiAPI/                 # [C# .NET 8 - Port 5005] REST-to-gRPC Transcoder, GrpcChannelPool & Aggregator
├── DichVuQuanLyNguoiDung/         # [C# .NET 8 - HTTP :5244 | gRPC :6244] Xác thực PBKDF2 & Phân quyền RBAC
├── DichVuDatVe/                   # [C# .NET 8 - HTTP :5086 | gRPC :6086] Đặt vé, Vé QR + gRPC Client gọi Python :6053
├── DichVuQuanLyPhim/              # [Python - HTTP :5081 | gRPC :6081] FastAPI + grpc.aio Phim, Thể loại & Đánh giá sao
├── DichVuQuanLySuatChieu/         # [Python - HTTP :5053 | gRPC :6053] FastAPI + grpc.aio 5 Phòng, Suất & SuatChieuGrpc
├── DichVuThanhToan/               # [Node.js - HTTP :5087 | gRPC :6087] @grpc/grpc-js gọi C# :6086 & Node.js :6089
├── DichVuThongBao/                # [Node.js - HTTP :5089 | gRPC :6089] @grpc/grpc-js ThongBaoGrpc & Hộp thư
├── GiaoDienKhachHang/             # [C# .NET 8 MVC - Port 5254] Web Khách hàng (Bắt buộc đăng nhập & Chống IDOR)
├── GiaoDienQuanTri/               # [C# .NET 8 MVC - Port 5074] Web Quản trị (AdminRoleAuthFilter RBAC & Soát vé QR)
├── Ảnh/                           # Kho tài nguyên Poster điện ảnh độ phân giải cao dùng chung
├── docker/init_db.py              # Kịch bản khởi tạo & nạp CSDL tự động Idempotent cho Docker SQL Server
├── Tao_CSDL.sql & CSDL_DatVeXemPhim_InsertData.sql # DDL 14 bảng chuẩn hóa & dữ liệu chuẩn Rạp CineGo
├── docker-compose.yml             # Điều phối toàn bộ 11 Containers với mạng nội bộ gRPC HTTP/2
└── ChayHeThong.bat & ChayDocker.bat # Kịch bản khởi chạy tự động trên Windows Host & Docker"""
    add_code_block(doc, "Cấu trúc tổ chức cây thư mục mã nguồn thực tế của hệ thống Polyglot SOA + gRPC:", tree_code)

    # --------------------------------------------------------------------------
    # 3.2. CÀI ĐẶT MÃ NGUỒN CÁC THÀNH PHẦN CỐT LÕI TRÊN 3 NGÔN NGỮ
    # --------------------------------------------------------------------------
    add_h1(doc, "3.2. Cài đặt mã nguồn thực tế Hợp đồng .proto, gRPC Server và gRPC Client trên 3 ngôn ngữ")

    add_h2(doc, "3.2.1. Cài đặt Hợp đồng Protocol Buffers liên dịch vụ (protos/suatchieu_service.proto & datve_service.proto)")
    add_para(doc, "Các tệp định nghĩa giao diện .proto đóng vai trò hợp đồng nhị phân bất biến giữa C#, Python và Node.js:")
    proto_code = """// Trích nguồn: protos/suatchieu_service.proto & protos/datve_service.proto
syntax = "proto3";
package cinego.suatchieu;
option csharp_namespace = "CineGo.Grpc.SuatChieu";

service SuatChieuGrpc {
  rpc KiemTraVaGiuGhe (GiuGheRequest) returns (GiuGheReply);
  rpc CapNhatTrangThaiGhe (CapNhatTrangThaiGheRequest) returns (CapNhatTrangThaiGheReply);
}

// Hợp đồng tại DichVuDatVe (C# :6086) phục vụ DichVuThanhToan (Node.js :6087):
service DatVeGrpc {
  rpc LayDonChoThanhToan (DonDatVeIdRequest) returns (ThongTinDonThanhToanReply);
  rpc XacNhanThanhToanVaPhatHanhVe (XacNhanThanhToanRequest) returns (XacNhanThanhToanReply);
  rpc HuyDonKhiHoanTien (HoanTienDonRequest) returns (HoanTienDonReply);
}"""
    add_code_block(doc, "Đoạn mã 3.1. Định nghĩa Hợp đồng gRPC Đông–Tây bằng Protocol Buffers v3:", proto_code)

    add_h2(doc, "3.2.2. Cài đặt Pool kênh HTTP/2 và Chuyển đổi REST-to-gRPC tại CongKetNoiAPI (C# .NET 8)")
    add_para(doc, "Tại CongKetNoiAPI/Services/GrpcChannelPool.cs và ReverseProxyController.cs, cổng Gateway duy trì kết nối HTTP/2 ghép kênh bền vững tới cả 6 dịch vụ đa ngôn ngữ và chuyển đổi mọi yêu cầu REST sang thông điệp nhị phân Protobuf:")
    gw_code = """// Trích nguồn: CongKetNoiAPI/Services/GrpcChannelPool.cs & Controllers/ReverseProxyController.cs
var handler = new SocketsHttpHandler {
    EnableMultipleHttp2Connections = true,
    PooledConnectionIdleTimeout = Timeout.InfiniteTimeSpan,
    KeepAlivePingDelay = TimeSpan.FromSeconds(30)
};
var channel = GrpcChannel.ForAddress(url, new GrpcChannelOptions { HttpHandler = handler });

// Chuyển đổi yêu cầu HTTP/REST sang lời gọi nhị phân gRPC HTTP/2:
var grpcClient = _grpcPool.GetClient(service.GrpcUrl);
var reply = await grpcClient.InvokeOperationAsync(new GrpcOperationRequest {
    Method = Request.Method, Path = targetPath, QueryString = qs, JsonBody = jsonBody
}, deadline: DateTime.UtcNow.AddSeconds(20));
Response.Headers["X-CineGo-Transport"] = "gRPC-HTTP2-Protobuf";"""
    add_code_block(doc, "Đoạn mã 3.2. Quản lý kênh HTTP/2 Multiplexing và chuyển đổi REST-to-gRPC tại CongKetNoiAPI:", gw_code)

    add_h2(doc, "3.2.3. Cài đặt gRPC Server bất đồng bộ (grpc.aio) giữ ghế 10 phút bằng Python (DichVuQuanLySuatChieu)")
    add_para(doc, "Tại DichVuQuanLySuatChieu/app.py, máy chủ bất đồng bộ grpc.aio.server() khởi chạy ngay trong vòng đời lifespan của ứng dụng Python trên cổng 6053 để phục vụ các lời gọi khóa ghế trực tiếp từ C# DichVuDatVe:")
    py_code = """# Trích nguồn: DichVuQuanLySuatChieu/app.py (Python FastAPI + grpc.aio - gRPC Port 6053)
class SuatChieuDomainGrpcServicer(suatchieu_service_pb2_grpc.SuatChieuGrpcServicer):
    async def KiemTraVaGiuGhe(self, request, context):
        with get_conn() as conn:
            cur = conn.cursor()
            # 1. Tự động giải phóng ghế giữ tạm đã quá hạn 10 phút
            cur.execute(\"\"\"UPDATE GheSuatChieu SET TrangThai = N'Trong', ThoiGianHetHan = NULL
                           WHERE MaSuatChieu = ? AND TrangThai = N'DangGiu' AND ThoiGianHetHan < GETDATE()\"\"\",
                        (request.ma_suat_chieu,))
            # 2. Kiểm tra tranh chấp ghế và khóa DangGiu 10 phút
            het_han = datetime.now() + timedelta(minutes=request.so_phut_giu or 10)
            cur.execute(f"UPDATE GheSuatChieu SET TrangThai = N'DangGiu', ThoiGianHetHan = ? WHERE MaGheSuatChieu IN ({ph})",
                        [het_han, *seat_ids])
            conn.commit()
            return suatchieu_service_pb2.GiuGheReply(thanh_cong=True, tong_tien=tong_tien, danh_sach_ghe=ghe_msgs)"""
    add_code_block(doc, "Đoạn mã 3.3. Máy chủ Python grpc.aio xử lý khóa giữ ghế 10 phút qua HTTP/2 Protobuf:", py_code)

    add_h2(doc, "3.2.4. Cài đặt C# DichVuDatVe vừa gọi gRPC sang Python vừa phục vụ gRPC cho Node.js")
    add_para(doc, "Tại DichVuDatVe (gRPC Port 6086), lớp DatVeService sử dụng SuatChieuGrpcClient để gọi sang Python (:6053), đồng thời lớp DatVeDomainGrpcService mở cổng phục vụ DichVuThanhToan (Node.js :6087) chốt đơn và sinh mã QR:")
    cs_code = """// Trích nguồn: DichVuDatVe/Services/DatVeService.cs & GrpcServices/DatVeDomainGrpcService.cs
// 1. C# gọi gRPC sang Python (:6053) để kiểm tra và khóa ghế 10 phút:
var giuReply = await _suatChieuGrpc.KiemTraVaGiuGheAsync(giuReq);
if (!giuReply.ThanhCong) throw new InvalidOperationException(giuReply.ThongBao);

// 2. C# phục vụ lời gọi gRPC từ Node.js (:6087) chốt đơn DaThanhToan, chốt ghế DaDat & phát hành Vé QR:
public override async Task<XacNhanThanhToanReply> XacNhanThanhToanVaPhatHanhVe(XacNhanThanhToanRequest req, ServerCallContext ctx)
{
    await _datVeService.CapNhatTrangThaiAsync(req.MaDatVe, "DaThanhToan"); // Gọi tiếp gRPC sang Python chốt DaDat
    var tickets = await _datVeService.PhatHanhVeChoDonDatVeAsync(req.MaDatVe);
    var reply = new XacNhanThanhToanReply { ThanhCong = true, SoVePhatHanh = tickets.Count };
    reply.DanhSachMaQr.AddRange(tickets.Select(t => t.MaQR));
    return reply;
}"""
    add_code_block(doc, "Đoạn mã 3.4. Giao tiếp gRPC hai chiều tại DichVuDatVe (C# .NET 8 — Port 6086):", cs_code)

    add_h2(doc, "3.2.5. Cài đặt Điều phối Thanh toán qua chuỗi gRPC bằng Node.js (@grpc/grpc-js)")
    add_para(doc, "Tại DichVuThanhToan/server.js (gRPC Port 6087), thư viện @grpc/grpc-js kết nối trực tiếp tới C# DichVuDatVe (:6086) và Node.js DichVuThongBao (:6089) để hoàn tất toàn bộ quy trình thanh toán, xuất vé QR và gửi thông báo:")
    node_code = """// Trích nguồn: DichVuThanhToan/server.js (Node.js + @grpc/grpc-js - gRPC Port 6087)
const datVeGrpcClient = new dvProto.DatVeGrpc(DATVE_GRPC_ADDR, grpc.credentials.createInsecure());
const thongBaoGrpcClient = new tbProto.ThongBaoGrpc(THONGBAO_GRPC_ADDR, grpc.credentials.createInsecure());

// 1. Gọi gRPC sang C# (:6086) kiểm tra trạng thái đơn đặt vé
const donInfo = await callGrpc(datVeGrpcClient, "LayDonChoThanhToan", { ma_dat_ve: maDatVe });
// 2. Ghi biên lai vào bảng ThanhToan rồi gọi gRPC sang C# chốt ghế (qua Python) & phát hành Vé QR
const confirmReply = await callGrpc(datVeGrpcClient, "XacNhanThanhToanVaPhatHanhVe", {
  ma_dat_ve: maDatVe, phuong_thuc: phuongThuc, ma_giao_dich: maGiaoDich
});
// 3. Gọi gRPC sang DichVuThongBao (:6089) đẩy thông báo hộp thư tự động cho khách hàng
await callGrpc(thongBaoGrpcClient, "GuiThongBaoNoiBo", {
  ma_nguoi_dung: donInfo.ma_nguoi_dung, tieu_de: `Đặt vé thành công đơn #${maDatVe}!`, noi_dung: msg
});"""
    add_code_block(doc, "Đoạn mã 3.5. Điều phối gRPC Liên dịch vụ từ Node.js sang C# và Dịch vụ Thông báo:", node_code)

    add_h2(doc, "3.2.6. Cài đặt Mã băm mật khẩu PBKDF2-HMAC-SHA256, Chống IDOR vé cá nhân và RBAC Quản trị")
    sec_code = """// 1. PBKDF2-HMAC-SHA256 (100.000 vòng, Salt 16B, FixedTimeEquals) - DichVuQuanLyNguoiDung:
byte[] hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(password), salt, 100_000, HashAlgorithmName.SHA256, 32);
return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);

// 2. Kiểm tra chủ sở hữu chống IDOR (GiaoDienKhachHang) & Bộ lọc RBAC toàn cục (GiaoDienQuanTri):
if (datVe == null || datVe.MaNguoiDung != maNguoiDung.Value) return RedirectToAction("Index", "LichSuDatVe");
if (!adminId.HasValue || (vaiTro != "QuanTri" && vaiTro != "NhanVien")) context.Result = new RedirectToActionResult("DangNhap", "TaiKhoan", null);"""
    add_code_block(doc, "Đoạn mã 3.6. Bảo mật mật khẩu PBKDF2 chuẩn NIST, cô lập vé chống IDOR và bộ lọc RBAC:", sec_code)

    # --------------------------------------------------------------------------
    # 3.3. ĐÓNG GÓI VÀ TRIỂN KHAI CONTAINER HÓA VỚI DOCKER & DOCKER COMPOSE
    # --------------------------------------------------------------------------
    add_h1(doc, "3.3. Đóng gói và triển khai Container hóa với Docker & Docker Compose (11 Containers)")
    add_para(doc, "Theo tài liệu kỹ thuật chính thức của Docker Inc. [13], toàn bộ 11 thành phần của hệ thống được đóng gói bằng kỹ thuật Multi-stage Builds và liên kết qua mạng cầu nối định danh DNS nội bộ cinego-net — nơi các kênh HTTP/2 gRPC kết nối trực tiếp qua tên định danh container (như http://dichvu-suatchieu:6053, dichvu-datve:6086, dichvu-thongbao:6089).")

    add_reference_box(doc, "Kiến trúc Container hóa, Multi-stage Builds & Điều phối mạng Docker Compose", [
        "[13] Docker Inc., \"Docker Engine & Docker Compose Specification Official Documentation — Multi-stage builds, User-defined bridge DNS networking & Startup order (service_completed_successfully)\", 2024. Nguồn xác thực: https://docs.docker.com/compose/"
    ])

    add_figure(doc, "ch3_docker_deployment.png",
               "Hình 3.1. Sơ đồ kiến trúc triển khai Container hóa hệ thống CineGo với Docker Compose (11 Containers & Mạng gRPC HTTP/2 nội bộ)",
               width_inches=6.35)

    docker_rows = [
        ["1. sqlserver", "mcr.microsoft.com/mssql/server:2022-latest", "14330 -> 1433", "Lưu trữ CSDL_DatVeXemPhim (14 bảng) trên Volume cinego_mssql_data (tránh xung đột cổng 1433 của máy chủ Host)."],
        ["2. db-init", "Python 3.12 + pyodbc (docker/init_db.py)", "One-shot nội bộ", "Tự động kiểm tra và chạy Tao_CSDL.sql + InsertData.sql theo cơ chế Idempotent trước khi mở các dịch vụ gRPC."],
        ["3. dichvu-nguoidung", "mcr.microsoft.com/dotnet/aspnet:8.0", "5244, gRPC 6244", "Multi-stage build C# .NET 8; phục vụ xác thực PBKDF2 và quản trị RBAC qua gRPC HTTP/2 cổng 6244."],
        ["4. dichvu-phim", "python:3.12-slim + msodbcsql18 + grpcio", "5081, gRPC 6081", "Tự động biên dịch cinego_gateway.proto khi build image; phục vụ Phim, Thể loại & Đánh giá qua gRPC 6081."],
        ["5. dichvu-suatchieu", "python:3.12-slim + msodbcsql18 + grpcio", "5053, gRPC 6053", "Biên dịch suatchieu_service.proto; phục vụ 5 Phòng chiếu, Lịch chiếu và SuatChieuGrpc trên cổng 6053."],
        ["6. dichvu-datve", "mcr.microsoft.com/dotnet/aspnet:8.0", "5086, gRPC 6086", "Cấu hình SUATCHIEU_GRPC_URL=http://dichvu-suatchieu:6053; phục vụ DatVeGrpc và Vé QR trên cổng 6086."],
        ["7. dichvu-thongbao", "node:22-alpine + @grpc/grpc-js", "5089, gRPC 6089", "Phục vụ hộp thư thông báo người dùng và hợp đồng nội bộ ThongBaoGrpc trên cổng 6089."],
        ["8. dichvu-thanhtoan", "node:22-alpine + @grpc/grpc-js", "5087, gRPC 6087", "Kết nối gRPC tới dichvu-datve:6086 và dichvu-thongbao:6089 để điều phối thanh toán, xuất vé QR & hoàn tiền."],
        ["9. congketnoiapi", "mcr.microsoft.com/dotnet/aspnet:8.0", "5005 -> 5005", "Cổng REST-to-gRPC Transcoder & HTTP/2 Multiplexing Aggregator kết nối tới cả 6 cổng gRPC nội bộ."],
        ["10. giaodien-khachhang", "mcr.microsoft.com/dotnet/aspnet:8.0", "5254 -> 5254", "Web MVC Khách hàng; gắn volume ./Ảnh:/app/Ảnh hiển thị Poster; gọi http://congketnoiapi:5005."],
        ["11. giaodien-quantri", "mcr.microsoft.com/dotnet/aspnet:8.0", "5074 -> 5074", "Web MVC Quản trị RBAC & Soát vé QR; gắn volume ./Ảnh:/app/Ảnh; gọi http://congketnoiapi:5005."]
    ]
    add_styled_table(doc, ["Tên Service Compose", "Base Image / Công nghệ", "Ánh xạ Cổng", "Nhiệm vụ & Kết nối gRPC trong Docker"],
                     docker_rows, col_widths=[1.3, 1.7, 0.95, 2.45],
                     caption="Bảng 3.2. Đặc tả cấu hình toàn bộ 11 Containers trong tệp docker-compose.yml")

    # --------------------------------------------------------------------------
    # 3.4. KIỂM THỬ HỆ THỐNG (gRPC HEALTH, EAST-WEST gRPC, SECURITY & E2E)
    # --------------------------------------------------------------------------
    add_h1(doc, "3.4. Kiểm thử hệ thống (gRPC Health Check, Chuỗi gRPC Liên dịch vụ, Bảo mật IDOR/RBAC & E2E)")

    add_h2(doc, "3.4.1. Kết quả kiểm thử sức khỏe 06 kênh gRPC HTTP/2 qua API Gateway (/api/gateway/health)")
    health_rows = [
        ["DichVuQuanLyNguoiDung", "C# (.NET 8 + Grpc.AspNetCore)", "http://127.0.0.1:6244", "gRPC (HTTP/2 + Protobuf)", "Healthy (129 ms)", "PASS"],
        ["DichVuQuanLyPhim", "Python (FastAPI + grpc.aio)", "http://127.0.0.1:6081", "gRPC (HTTP/2 + Protobuf)", "Healthy (17 ms)", "PASS"],
        ["DichVuQuanLySuatChieu", "Python (FastAPI + grpc.aio)", "http://127.0.0.1:6053", "gRPC (HTTP/2 + Protobuf)", "Healthy (13 ms)", "PASS"],
        ["DichVuDatVe", "C# (.NET 8 + Grpc.AspNetCore)", "http://127.0.0.1:6086", "gRPC (HTTP/2 + Protobuf)", "Healthy (126 ms)", "PASS"],
        ["DichVuThanhToan", "Node.js (Express + @grpc/grpc-js)", "http://127.0.0.1:6087", "gRPC (HTTP/2 + Protobuf)", "Healthy (52 ms)", "PASS"],
        ["DichVuThongBao", "Node.js (Express + @grpc/grpc-js)", "http://127.0.0.1:6089", "gRPC (HTTP/2 + Protobuf)", "Healthy (52 ms)", "PASS"]
    ]
    add_styled_table(doc, ["Định danh Dịch vụ", "Nền tảng Ngôn ngữ & gRPC", "Điểm cuối gRPC", "Giao thức xác nhận", "Độ trễ thực tế", "Kết quả"],
                     health_rows, col_widths=[1.42, 1.38, 1.15, 1.15, 0.78, 0.52],
                     caption="Bảng 3.3. Kết quả kiểm thử thực tế RPC CheckHealth tới 6/6 máy chủ gRPC đa ngôn ngữ")

    add_h2(doc, "3.4.2. Kết quả chạy bộ Kiểm thử Tích hợp Tự động 18 kịch bản (tests/test_integration_soa_grpc.py)")
    add_para(doc, "Hệ thống sử dụng kịch bản kiểm thử tích hợp tự động toàn diện tại tests/test_integration_soa_grpc.py để chạy kiểm chứng thực tế đồng thời 9 tiến trình (C#, Python, Node.js, Gateway và 2 Web MVC) trên dữ liệu thật của SQL Server, bao phủ cả luồng thành công lẫn toàn bộ 4 tình huống đặc thù và đối soát trạng thái chưa rõ. Bảng 3.4 dưới đây được trích xuất trực tiếp từ kết quả thực thi thực tế lưu tại tests/ket_qua_kiem_thu.json:")

    test_json_path = os.path.join(WORKSPACE_DIR, "tests", "ket_qua_kiem_thu.json")
    live_test_rows = []
    if os.path.exists(test_json_path):
        with open(test_json_path, "r", encoding="utf-8") as tf:
            tdata = json.load(tf)
        for c in tdata.get("cases", []):
            live_test_rows.append([
                f"{c['tcId']}\n({c['category']})",
                c["title"],
                c["input"],
                c["expected"],
                c["actual"],
                c["status"],
            ])
    else:
        live_test_rows.append(["N/A", "Chưa tìm thấy tệp ket_qua_kiem_thu.json", "-", "-", "-", "PENDING"])

    add_styled_table(
        doc,
        ["Mã & Nhóm", "Tên tình huống kiểm thử", "Dữ liệu đầu vào", "Kết quả mong đợi", "Kết quả thực tế", "KQ"],
        live_test_rows,
        col_widths=[0.95, 1.35, 1.15, 1.20, 1.25, 0.50],
        caption="Bảng 3.4. Kết quả thực nghiệm 18 tình huống kiểm thử tích hợp tự động toàn hệ thống (tests/ket_qua_kiem_thu.json)",
    )

    add_h2(doc, "3.4.3. Tài liệu API, Khả năng chạy lại từ mã nguồn và Tái hiện tình huống đặc thù")
    repro_rows = [
        ["Tài liệu Hợp đồng API (OpenAPI, gRPC & Postman)", "docs/openapi_gateway.yaml, docs/grpc_contracts.md, docs/CineGo_SOA_gRPC.postman_collection.json, docs/cinego_api_requests.http, http://localhost:5005/docs"],
        ["Cấu hình mẫu & Khởi tạo CSDL", ".env.example, Tao_CSDL.sql (14 bảng 3NF), CSDL_DatVeXemPhim_InsertData.sql, docker/init_db.py"],
        ["Tài khoản mẫu đủ 3 vai trò", "QuanTri: admin@cinego.vn / admin123 | NhanVien: nhanvien@cinego.vn / 123456 | KhachHang: buituananh@gmail.com / 123456"],
        ["Thứ tự khởi chạy & Tái hiện tình huống đặc thù", "ChayHeThong.bat / docker compose up -d --build; hướng dẫn tái hiện 4 tình huống đặc thù (Đồng thời, Lặp, Bù lỗi giữa quy trình, Chậm phản hồi đối soát ChoXuLy) trong README.md"],
        ["Bộ kiểm thử tích hợp tự động 18 kịch bản", "python tests\\test_integration_soa_grpc.py (xuất tests/ket_qua_kiem_thu.json & tests/BAO_CAO_KIEM_THU.md)"],
        ["Bảng phân công & Tự đánh giá thành viên", "Bang_Phan_Cong_Va_Tu_Danh_Gia.md và Mục 3.5.3 của Báo cáo"]
    ]
    add_styled_table(
        doc,
        ["Thành phần bàn giao chạy lại", "Tệp nguồn & Hướng dẫn chi tiết trong README.md"],
        repro_rows,
        col_widths=[2.0, 4.4],
        caption="Bảng 3.5. Danh mục thành phần đảm bảo khả năng chạy lại và kiểm chứng độc lập của hệ thống",
    )

    # --------------------------------------------------------------------------
    # 3.5. ĐÁNH GIÁ KẾT QUẢ ĐẠT ĐƯỢC VÀ HƯỚNG PHÁT TRIỂN
    # --------------------------------------------------------------------------
    add_h1(doc, "3.5. Đánh giá kết quả đạt được và hướng phát triển hệ thống")
    add_para(doc, "Hệ thống Đặt Vé Xem Phim Rạp CineGo đã đạt được trọn vẹn các tiêu chuẩn kỹ thuật của một kiến trúc hướng dịch vụ đa ngôn ngữ hiện đại:")
    add_bullet(doc, "Hoàn thiện mạng lưới giao tiếp gRPC (HTTP/2 + Protocol Buffers) xuyên 3 ngôn ngữ: ",
               "Kết hợp hài hòa giữa cổng chuyển đổi REST-to-gRPC tại CongKetNoiAPI (:5005) và các hợp đồng gRPC Đông–Tây định kiểu mạnh (.proto) kết nối trực tiếp C# (.NET 8), Python (FastAPI/grpc.aio) và Node.js (@grpc/grpc-js), giúp các dịch vụ phối hợp nghiệp vụ giữ ghế, thanh toán, sinh vé QR và gửi thông báo nhanh chóng mà không xâm phạm bảng dữ liệu thuộc quyền ghi của nhau.")
    add_bullet(doc, "Chuẩn hóa CSDL 3NF/BCNF tinh gọn & Bảo mật toàn diện: ",
               "Loại bỏ hoàn toàn bảng dư thừa RapChieu ngoài phạm vi 01 rạp, chuẩn hóa đúng 14 bảng dữ liệu sạch; áp dụng mã băm mật khẩu PBKDF2-HMAC-SHA256 chuẩn NIST, bắt buộc đăng nhập đặt vé, chống lỗ hổng IDOR trên vé cá nhân, kiểm soát RBAC Quản trị kèm phân hệ Quản lý đặt vé & Soát vé QR, và đóng gói trọn gói 11 Containers trên Docker Compose.")
    add_bullet(doc, "Hướng phát triển tiếp theo: ",
               "(1) Bổ sung mã hóa mTLS (Mutual TLS) cho các kênh gRPC nội bộ khi triển khai trên cụm Kubernetes đa máy chủ; (2) Kết hợp gRPC Server-Streaming hoặc SignalR để đẩy biến động ghế ngồi thời gian thực lên màn hình chọn ghế; (3) Tích hợp thêm hàng đợi sự kiện (RabbitMQ / Kafka) và cổng thanh toán VNPAY/MoMo Production.")

    add_h2(doc, "3.5.3. Bảng phân công công việc, minh chứng đóng góp và tự đánh giá của thành viên")
    add_para(doc, "Chi tiết phân công nhiệm vụ, hiện vật đóng góp và tự đánh giá của các thành viên trong nhóm (biểu mẫu tổng hợp đã điền sẵn danh mục mã nguồn thực tế trong tệp Bang_Phan_Cong_Va_Tu_Danh_Gia.md):", indent=False)
    member_rows = [
        ["1", "(Thành viên 1 — Nhóm trưởng)", "Kiến trúc Polyglot SOA/gRPC, API Gateway (CongKetNoiAPI), JWT RBAC/IDOR, Truy vết Correlation ID & Tổng hợp Báo cáo", "protos/*.proto, CongKetNoiAPI/*, TraceLogStore.cs, JwtValidator.cs, BaoCao Word", "...%", ".../10"],
        ["2", "(Thành viên 2)", "Dịch vụ C# (.NET 8): DichVuQuanLyNguoiDung (PBKDF2 + JWT), DichVuDatVe (Máy trạng thái, Bù ghế, Gia hạn, Vé QR) & CSDL 14 bảng", "DichVuQuanLyNguoiDung/*, DichVuDatVe/*, Tao_CSDL.sql, InsertData.sql", "...%", ".../10"],
        ["3", "(Thành viên 3)", "Dịch vụ Python (Phim/Đánh giá, Suất/Phòng/Ghế khóa UPDLOCK) & Dịch vụ Node.js (Thanh toán ChoXuLy->doi-soat, Thông báo gRPC)", "DichVuQuanLyPhim/app.py, DichVuQuanLySuatChieu/app.py, DichVuThanhToan/server.js, DichVuThongBao/server.js", "...%", ".../10"],
        ["4", "(Thành viên 4)", "Giao diện Web MVC Khách hàng/Quản trị, Docker Compose 11 containers, Postman Collection & Kiểm thử tự động 18 kịch bản", "GiaoDienKhachHang/*, GiaoDienQuanTri/*, docker-compose.yml, tests/test_integration_soa_grpc.py, docs/*", "...%", ".../10"]
    ]
    add_styled_table(
        doc,
        ["STT", "Họ tên & MSSV", "Nhiệm vụ đảm nhiệm", "Minh chứng đóng góp", "Tỷ lệ", "Tự đánh giá"],
        member_rows,
        col_widths=[0.42, 1.15, 1.95, 1.75, 0.55, 0.58],
        caption="Bảng 3.6. Bảng phân công nhiệm vụ, minh chứng đóng góp và tự đánh giá thành viên",
    )


def build_references(doc):
    add_chapter_title(doc, "Phụ Lục", "Tài Liệu Tham Khảo Chính Thống")
    add_para(doc, "Toàn bộ khái niệm lý thuyết, nguyên lý thiết kế dịch vụ SOA, chuẩn giao thức gRPC, khung nhị phân HTTP/2, đặc tả Protocol Buffers v3, chuẩn mật mã học PBKDF2, mô hình phân quyền RBAC, phòng chống lỗ hổng IDOR, quy tắc chuẩn hóa CSDL 3NF/BCNF và quyết định lựa chọn ngôn ngữ công nghệ trong báo cáo đều được trích dẫn từ 16 nguồn tiêu chuẩn quốc tế và tài liệu chính hãng có xác thực dưới đây (trình bày theo chuẩn IEEE):", indent=False)

    refs = [
        "[1] C. M. MacKenzie, K. Laskey, F. McCabe, P. F. Brown, and R. Metz, \"Reference Model for Service Oriented Architecture 1.0 (OASIS SOA-RM),\" OASIS Standard, Organization for the Advancement of Structured Information Standards, Oct. 12, 2006. [Online]. Available: https://docs.oasis-open.org/soa-rm/v1.0/soa-rm.pdf",
        "[2] T. Erl, SOA: Principles of Service Design. Upper Saddle River, NJ, USA: Prentice Hall / Pearson Education, 2007, ISBN: 978-0132344821.",
        "[3] R. T. Fielding, \"Architectural Styles and the Design of Network-based Software Architectures,\" Ph.D. dissertation, Dept. Inf. Comput. Sci., Univ. of California, Irvine, CA, USA, 2000 (Chapter 5: Representational State Transfer - REST). [Online]. Available: https://ics.uci.edu/~fielding/pubs/dissertation/rest_arch_style.htm",
        "[4] C. de la Torre, B. Wagner, and M. Rousos, .NET Microservices: Architecture for Containerized .NET Applications, Edition v8.0. Redmond, WA, USA: Microsoft Corporation, 2024 (API Gateway pattern, Gateway Aggregation & gRPC Inter-process Communication). [Online]. Available: https://learn.microsoft.com/en-us/dotnet/architecture/microservices/",
        "[5] C. Richardson, Microservices Patterns: With Examples in Java. Shelter Island, NY, USA: Manning Publications, 2018, ISBN: 978-1617294549 (Chapter 3: Interprocess Communication using gRPC & Chapter 8: API Gateway Pattern). [Online]. Available: https://microservices.io/patterns/",
        "[6] M. Fowler, \"PolyglotProgramming,\" MartinFowler.com (Thoughtworks), Dec. 5, 2006. [Online]. Available: https://martinfowler.com/bliki/PolyglotProgramming.html",
        "[7] P. A. Grassi et al., \"Digital Identity Guidelines: Authentication and Lifecycle Management,\" National Institute of Standards and Technology, Gaithersburg, MD, USA, NIST Special Publication 800-63B, Section 5.1.1.2 (Memorized Secret Verifiers - PBKDF2), Jun. 2017 [https://pages.nist.gov/800-63-3/sp800-63b.html]; K. Moriarty et al., \"PKCS #5: Password-Based Cryptography Specification Version 2.1,\" IETF RFC 8018, Jan. 2017 [https://datatracker.ietf.org/doc/html/rfc8018]; and OWASP Foundation, \"Password Storage Cheat Sheet\" [https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html].",
        "[8] D. F. Ferraiolo, R. Sandhu, S. Gavrila, D. R. Kuhn, and R. Chandramouli, \"Proposed NIST Standard for Role-Based Access Control\" (basis of ANSI INCITS 359-2004), ACM Trans. Inf. Syst. Secur. (TISSEC), vol. 4, no. 3, pp. 224–274, Aug. 2001 [https://csrc.nist.gov/projects/role-based-access-control]; and OWASP Foundation, \"Insecure Direct Object Reference Prevention Cheat Sheet\" [https://cheatsheetseries.owasp.org/cheatsheets/Insecure_Direct_Object_Reference_Prevention_Cheat_Sheet.html].",
        "[9] E. F. Codd, \"A Relational Model of Data for Large Shared Data Banks,\" Commun. ACM, vol. 13, no. 6, pp. 377–387, Jun. 1970; and A. Silberschatz, H. F. Korth, and S. Sudarshan, Database System Concepts, 7th ed. New York, NY, USA: McGraw-Hill, 2019, ISBN: 978-0078022159 (Chapter 7: Relational Database Design — 3NF & BCNF).",
        "[10] Microsoft Corporation, \"Overview for gRPC on .NET 8.0 (Grpc.AspNetCore, Kestrel HTTP/2 Endpoints, GrpcChannel & GrpcClientFactory),\" Microsoft Learn, 2024. [Online]. Available: https://learn.microsoft.com/en-us/aspnet/core/grpc/?view=aspnetcore-8.0",
        "[11] S. Ramírez, \"FastAPI Official Documentation: ASGI Lifespan & Concurrency\" [https://fastapi.tiangolo.com/] and The gRPC Authors, \"gRPC Python AsyncIO API Reference (grpc.aio)\" [https://grpc.github.io/grpc/python/grpc_asyncio.html].",
        "[12] OpenJS Foundation, \"Node.js Official Documentation: Non-Blocking Asynchronous Event Loop\" [https://nodejs.org/en/learn/asynchronous-work/overview-of-blocking-vs-non-blocking] and CNCF gRPC, \"@grpc/grpc-js Pure JavaScript gRPC Library\" [https://github.com/grpc/grpc-node].",
        "[13] Docker Inc., \"Docker Engine & Docker Compose Specification Official Documentation: Multi-stage builds, User-defined bridge networks, and Startup order control,\" 2024. [Online]. Available: https://docs.docker.com/compose/",
        "[14] Cloud Native Computing Foundation (CNCF) and Google LLC, \"gRPC Official Documentation: Core Concepts, Architecture and Lifecycle,\" 2024. [Online]. Available: https://grpc.io/docs/what-is-grpc/core-concepts/",
        "[15] M. Thomson and C. Benfield, Eds., \"HTTP/2,\" Internet Engineering Task Force (IETF), Request for Comments (RFC) 9113, Jun. 2022. [Online]. Available: https://datatracker.ietf.org/doc/html/rfc9113",
        "[16] Google LLC, \"Protocol Buffers Version 3 (proto3) Language Guide & Binary Wire Format,\" Google Developers Documentation, 2024. [Online]. Available: https://protobuf.dev/programming-guides/proto3/"
    ]

    for ref in refs:
        p = doc.add_paragraph()
        p.alignment = WD_ALIGN_PARAGRAPH.JUSTIFY
        p.paragraph_format.left_indent = Inches(0.38)
        p.paragraph_format.first_line_indent = Inches(-0.38)
        p.paragraph_format.space_after = Pt(6)
        p.paragraph_format.line_spacing = 1.24
        idx_end = ref.find("]") + 1
        rb = p.add_run(ref[:idx_end] + " ")
        rb.font.name = "Times New Roman"
        rb.font.size = Pt(11.5)
        rb.font.bold = True
        rb.font.color.rgb = RGBColor(30, 58, 138)
        rt = p.add_run(ref[idx_end + 1:])
        rt.font.name = "Times New Roman"
        rt.font.size = Pt(11.5)


def main():
    print("Đang khởi tạo tài liệu báo cáo Word 3 chương (Polyglot SOA + gRPC HTTP/2)...")
    doc = configure_document()
    build_cover_and_toc(doc)
    build_chapter_1(doc)
    build_chapter_2_part_a(doc)
    build_chapter_2_part_b(doc)
    build_chapter_3(doc)
    build_references(doc)

    doc.save(OUTPUT_DOCX)
    size_kb = os.path.getsize(OUTPUT_DOCX) / 1024.0
    print(f"Xuất báo cáo thành công: {OUTPUT_DOCX} ({size_kb:.1f} KB)")
    print(f"Tổng số đoạn văn (paragraphs): {len(doc.paragraphs)}")
    print(f"Tổng số bảng biểu + khung trích dẫn / mã nguồn (tables): {len(doc.tables)}")
    print(f"Tổng số sơ đồ nhúng (inline_shapes): {len(doc.inline_shapes)}")


if __name__ == "__main__":
    main()
