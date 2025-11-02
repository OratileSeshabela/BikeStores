using BikeStores.Models;
using BikeStores.ViewModels;
using ClosedXML.Excel;
using DocumentFormat.OpenXml.Bibliography;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Configuration;
using System.Web.Mvc;

namespace BikeStores.Controllers
{
    public class ReportController : Controller
    {
        private readonly BikeStoresEntities db = new BikeStoresEntities();
        private readonly string archiveDir = "~/Reports/Archive/";

        public ReportController()
        {
            try
            {
                var path = System.Web.Hosting.HostingEnvironment.MapPath(archiveDir);
                if (!Directory.Exists(path)) Directory.CreateDirectory(path);
            }
            catch { /* ignore */ }
        }

        public async Task<ActionResult> Index(string reportType = "popular")
        {
            var vm = new ReportVM { ReportType = reportType, Archive = GetArchive() };

            switch (reportType)
            {
                case "popular": vm.Popular = await PopularProducts(); break;
                case "sales": vm.Sales = await SalesTimeline(); break;
                case "customer": vm.Customers = await CustomerRanking(); break;
                case "staff": vm.Staffs = await StaffRanking(); break;
                case "store": vm.Stores = await StoreRanking(); break;
            }

            return View(vm);
        }

        // -------- data -----------
        private async Task<List<PopularRow>> PopularProducts() =>
            await (from oi in db.order_items
                   join p in db.products on oi.product_id equals p.product_id
                   join b in db.brands on p.brand_id equals b.brand_id
                   join c in db.categories on p.category_id equals c.category_id
                   group oi by new { p.product_name, b.brand_name, c.category_name } into g
                   orderby g.Sum(x => x.quantity) descending
                   select new PopularRow
                   {
                       Product = g.Key.product_name,
                       Brand = g.Key.brand_name,
                       Category = g.Key.category_name,
                       Units = g.Sum(x => x.quantity),
                       Revenue = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                   }).Take(10).ToListAsync();

        private async Task<List<SalesRow>> SalesTimeline() =>
            await (from o in db.orders
                   join oi in db.order_items on o.order_id equals oi.order_id
                   group oi by DbFunctions.TruncateTime(o.order_date) into g
                   orderby g.Key
                   select new SalesRow
                   {
                       Date = g.Key.Value,
                       Orders = g.Select(x => x.order_id).Distinct().Count(),
                       Quantity = g.Sum(x => x.quantity),
                       Revenue = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                   }).ToListAsync();

        private async Task<List<CustomerRow>> CustomerRanking() =>
            await (from o in db.orders
                   join c in db.customers on o.customer_id equals c.customer_id
                   join oi in db.order_items on o.order_id equals oi.order_id
                   group oi by new { c.customer_id, c.first_name, c.last_name, c.email } into g
                   orderby g.Sum(x => x.quantity * x.list_price * (1 - x.discount)) descending
                   select new CustomerRow
                   {
                       Name = g.Key.first_name + " " + g.Key.last_name,
                       Email = g.Key.email,
                       Orders = g.Select(x => x.order_id).Distinct().Count(),
                       Quantity = g.Sum(x => x.quantity),
                       Revenue = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                   }).Take(15).ToListAsync();

        private async Task<List<StaffRow>> StaffRanking() =>
            await (from o in db.orders
                   join s in db.staffs on o.staff_id equals s.staff_id
                   join oi in db.order_items on o.order_id equals oi.order_id
                   group oi by new { s.staff_id, s.first_name, s.last_name, s.email } into g
                   orderby g.Sum(x => x.quantity * x.list_price * (1 - x.discount)) descending
                   select new StaffRow
                   {
                       Name = g.Key.first_name + " " + g.Key.last_name,
                       Email = g.Key.email,
                       Sales = g.Select(x => x.order_id).Distinct().Count(),
                       Quantity = g.Sum(x => x.quantity),
                       Revenue = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                   }).ToListAsync();

        private async Task<List<StoreRow>> StoreRanking() =>
            await (from o in db.orders
                   join s in db.stores on o.store_id equals s.store_id
                   join oi in db.order_items on o.order_id equals oi.order_id
                   group oi by new { s.store_id, s.store_name, s.city, s.state } into g
                   orderby g.Sum(x => x.quantity * x.list_price * (1 - x.discount)) descending
                   select new StoreRow
                   {
                       Store = g.Key.store_name,
                       Location = g.Key.city + ", " + g.Key.state,
                       Orders = g.Select(x => x.order_id).Distinct().Count(),
                       Quantity = g.Sum(x => x.quantity),
                       Revenue = g.Sum(x => x.quantity * x.list_price * (1 - x.discount))
                   }).ToListAsync();

        // -------- archive ----------
        private List<ArchiveItem> GetArchive()
        {
            var path = Server.MapPath(archiveDir);
            if (!Directory.Exists(path)) return new List<ArchiveItem>();
            return Directory.GetFiles(path).Where(f => !f.EndsWith("_desc.txt"))
                .Select(f => new FileInfo(f))
                .OrderByDescending(f => f.CreationTime)
                .Select(f => new ArchiveItem
                {
                    FileName = f.Name,
                    Extension = f.Extension,
                    Created = f.CreationTime,
                    Notes = System.IO.File.Exists(Path.Combine(path, Path.GetFileNameWithoutExtension(f.Name) + "_desc.txt"))
                        ? System.IO.File.ReadAllText(Path.Combine(path, Path.GetFileNameWithoutExtension(f.Name) + "_desc.txt"))
                        : ""
                }).ToList();
        }

        // -------- export ----------
        [HttpPost]
        public async Task<ActionResult> SaveReport(string reportType, string fileType, string fileName)
        {
            var folder = Server.MapPath(archiveDir);
            var full = Path.Combine(folder, (fileName ?? ("BikeStore_Report_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"))) + fileType);

            switch (reportType)
            {
                case "popular":
                    var pop = await PopularProducts();
                    if (fileType == ".pdf") BuildPopularPdf(pop, full); else BuildPopularXlsx(pop, full);
                    break;
                case "sales":
                    var sales = await SalesTimeline();
                    if (fileType == ".pdf") BuildSalesPdf(sales, full); else BuildSalesXlsx(sales, full);
                    break;
                case "customer":
                    var cust = await CustomerRanking();
                    if (fileType == ".pdf") BuildCustomerPdf(cust, full); else BuildCustomerXlsx(cust, full);
                    break;
                case "staff":
                    var staff = await StaffRanking();
                    if (fileType == ".pdf") BuildStaffPdf(staff, full); else BuildStaffXlsx(staff, full);
                    break;
                case "store":
                    var stores = await StoreRanking();
                    if (fileType == ".pdf") BuildStorePdf(stores, full); else BuildStoreXlsx(stores, full);
                    break;
            }
            return Json(new { success = true, message = "Report saved." });
        }

        [HttpGet]
        public ActionResult Download(string fileName)
        {
            var path = Path.Combine(Server.MapPath(archiveDir), fileName);
            if (!System.IO.File.Exists(path)) return HttpNotFound();
            var bytes = System.IO.File.ReadAllBytes(path);
            var mime = fileName.EndsWith(".pdf") ? "application/pdf" :
                       fileName.EndsWith(".xlsx") ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" :
                       "application/octet-stream";
            return File(bytes, mime, fileName);
        }

        [HttpPost]
        public ActionResult Delete(string fileName)
        {
            var folder = Server.MapPath(archiveDir);
            var file = Path.Combine(folder, fileName);
            var note = Path.Combine(folder, Path.GetFileNameWithoutExtension(fileName) + "_desc.txt");
            if (System.IO.File.Exists(file)) System.IO.File.Delete(file);
            if (System.IO.File.Exists(note)) System.IO.File.Delete(note);
            return Json(new { success = true, message = "Deleted." });
        }

        [HttpPost]
        public ActionResult SaveNotes(string fileName, string notes)
        {
            var folder = Server.MapPath(archiveDir);
            var note = Path.Combine(folder, Path.GetFileNameWithoutExtension(fileName) + "_desc.txt");
            System.IO.File.WriteAllText(note, notes ?? "");
            return Json(new { success = true, message = "Saved." });
        }

        // -------- PDF helpers (minimal, clean) --------
        private static void AddTitle(Document d, string t)
        {
            var f = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16);
            var p = new Paragraph(t, f) { Alignment = Element.ALIGN_CENTER, SpacingAfter = 12f };
            d.Add(p);
            d.Add(new Paragraph($"Generated: {DateTime.Now:yyyy-MM-dd HH:mm}") { Alignment = Element.ALIGN_RIGHT, SpacingAfter = 10f });
        }
        private static PdfPTable Table(int cols, params string[] headers)
        {
            var tbl = new PdfPTable(cols) { WidthPercentage = 100 };
            var hf = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 11);
            foreach (var h in headers) tbl.AddCell(new PdfPCell(new Phrase(h, hf)) { BackgroundColor = BaseColor.LIGHT_GRAY });
            return tbl;
        }

        private void BuildPopularPdf(IEnumerable<PopularRow> data, string path)
        {
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                PdfWriter.GetInstance(doc, new FileStream(path, FileMode.Create));
                doc.Open(); AddTitle(doc, "Top 10 Popular Products");
                var t = Table(5, "Product", "Brand", "Category", "Units", "Revenue");
                foreach (var r in data)
                {
                    t.AddCell(r.Product); t.AddCell(r.Brand); t.AddCell(r.Category);
                    t.AddCell(r.Units.ToString()); t.AddCell(r.Revenue.ToString("C"));
                }
                doc.Add(t); doc.Close();
            }
        }
        private void BuildSalesPdf(IEnumerable<SalesRow> data, string path)
        {
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                PdfWriter.GetInstance(doc, new FileStream(path, FileMode.Create));
                doc.Open(); AddTitle(doc, "Sales Timeline");
                var t = Table(4, "Date", "Orders", "Quantity", "Revenue");
                foreach (var r in data)
                {
                    t.AddCell(r.Date.ToString("yyyy-MM-dd"));
                    t.AddCell(r.Orders.ToString());
                    t.AddCell(r.Quantity.ToString());
                    t.AddCell(r.Revenue.ToString("C"));
                }
                doc.Add(t); doc.Close();
            }
        }
        private void BuildCustomerPdf(IEnumerable<CustomerRow> data, string path)
        {
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                PdfWriter.GetInstance(doc, new FileStream(path, FileMode.Create));
                doc.Open(); AddTitle(doc, "Top Customers");
                var t = Table(5, "Rank", "Customer", "Email", "Orders", "Revenue");
                var i = 1;
                foreach (var r in data)
                {
                    t.AddCell(i++.ToString()); t.AddCell(r.Name); t.AddCell(r.Email);
                    t.AddCell(r.Orders.ToString()); t.AddCell(r.Revenue.ToString("C"));
                }
                doc.Add(t); doc.Close();
            }
        }
        private void BuildStaffPdf(IEnumerable<StaffRow> data, string path)
        {
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                PdfWriter.GetInstance(doc, new FileStream(path, FileMode.Create));
                doc.Open(); AddTitle(doc, "Staff Performance");
                var t = Table(5, "Rank", "Staff", "Email", "Sales", "Revenue");
                var i = 1;
                foreach (var r in data)
                {
                    t.AddCell(i++.ToString()); t.AddCell(r.Name); t.AddCell(r.Email);
                    t.AddCell(r.Sales.ToString()); t.AddCell(r.Revenue.ToString("C"));
                }
                doc.Add(t); doc.Close();
            }
        }
        private void BuildStorePdf(IEnumerable<StoreRow> data, string path)
        {
            using (var doc = new Document(PageSize.A4, 36, 36, 36, 36))
            {
                PdfWriter.GetInstance(doc, new FileStream(path, FileMode.Create));
                doc.Open(); AddTitle(doc, "Store Performance");
                var t = Table(5, "Rank", "Store", "Location", "Orders", "Revenue");
                var i = 1;
                foreach (var r in data)
                {
                    t.AddCell(i++.ToString()); t.AddCell(r.Store); t.AddCell(r.Location);
                    t.AddCell(r.Orders.ToString()); t.AddCell(r.Revenue.ToString("C"));
                }
                doc.Add(t); doc.Close();
            }
        }

        // -------- Excel (compact) --------
        private void BuildPopularXlsx(IEnumerable<PopularRow> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Popular");
                ws.Cell(1, 1).Value = "Top 10 Popular Products";
                ws.Cell(2, 1).InsertTable(data.Select(x => new
                { x.Product, x.Brand, x.Category, x.Units, Revenue = x.Revenue }));
                ws.Columns().AdjustToContents(); wb.SaveAs(path);
            }
        }
        private void BuildSalesXlsx(IEnumerable<SalesRow> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Sales");
                ws.Cell(1, 1).Value = "Sales Timeline";
                ws.Cell(2, 1).InsertTable(data.Select(x => new
                { Date = x.Date, x.Orders, x.Quantity, Revenue = x.Revenue }));
                ws.Columns().AdjustToContents(); wb.SaveAs(path);
            }
        }
        private void BuildCustomerXlsx(IEnumerable<CustomerRow> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Customers");
                ws.Cell(1, 1).Value = "Top Customers";
                var i = 1;
                var rows = data.Select(x => new { Rank = i++, x.Name, x.Email, x.Orders, Revenue = x.Revenue });
                ws.Cell(2, 1).InsertTable(rows);
                ws.Columns().AdjustToContents(); wb.SaveAs(path);
            }
        }
        private void BuildStaffXlsx(IEnumerable<StaffRow> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Staff");
                ws.Cell(1, 1).Value = "Staff Performance";
                var i = 1;
                var rows = data.Select(x => new { Rank = i++, x.Name, x.Email, Sales = x.Sales, Revenue = x.Revenue });
                ws.Cell(2, 1).InsertTable(rows);
                ws.Columns().AdjustToContents(); wb.SaveAs(path);
            }
        }
        private void BuildStoreXlsx(IEnumerable<StoreRow> data, string path)
        {
            using (var wb = new XLWorkbook())
            {
                var ws = wb.Worksheets.Add("Stores");
                ws.Cell(1, 1).Value = "Store Performance";
                var i = 1;
                var rows = data.Select(x => new { Rank = i++, x.Store, x.Location, x.Orders, Revenue = x.Revenue });
                ws.Cell(2, 1).InsertTable(rows);
                ws.Columns().AdjustToContents(); wb.SaveAs(path);
            }
        }
    }
}