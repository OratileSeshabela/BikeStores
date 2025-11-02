using BikeStores.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;

namespace BikeStores.Controllers
{
    public class StaffsController : Controller
    {
        private readonly BikeStoresEntities db = new BikeStoresEntities();

        // GET: Staffs/Create (for modal)
        public ActionResult Create()
        {
            ViewBag.store_id = new SelectList(db.stores, "store_id", "store_name");
            ViewBag.manager_id = new SelectList(db.staffs, "staff_id", "first_name");
                ViewBag.StoreList = new SelectList(db.stores.ToList(), "store_id", "store_name");
            ViewBag.ManagerList = new SelectList( db.staffs.ToList(), "staff_id", "first_name");
            return PartialView(); // important for modal
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(staff s)
        {
            if (ModelState.IsValid)
            {
                db.staffs.Add(s);
                await db.SaveChangesAsync();
                return RedirectToAction("Index", "Home");
            }
            ViewBag.store_id = new SelectList(db.stores, "store_id", "store_name", s.store_id);
            ViewBag.manager_id = new SelectList(db.staffs, "staff_id", "first_name", s.manager_id);
            return PartialView(s);
        }

        // GET: Staffs/Edit/5 (if you open as full page)
        public async Task<ActionResult> Edit(int id)
        {
            var s = await db.staffs.FindAsync(id);
            if (s == null) return HttpNotFound();
            ViewBag.store_id = new SelectList(db.stores, "store_id", "store_name", s.store_id);
            ViewBag.manager_id = new SelectList(db.staffs, "staff_id", "first_name", s.manager_id);
            return View(s);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(staff s)
        {
            if (ModelState.IsValid)
            {
                db.Entry(s).State = EntityState.Modified;
                await db.SaveChangesAsync();
                return RedirectToAction("Index", "Home");
            }
            ViewBag.store_id = new SelectList(db.stores, "store_id", "store_name", s.store_id);
            ViewBag.manager_id = new SelectList(db.staffs, "staff_id", "first_name", s.manager_id);
            return View(s);
        }
    

        // POST: staffs/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            staff staff = db.staffs.Find(id);
            db.staffs.Remove(staff);
            db.SaveChanges();
            return RedirectToAction("Index");
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                db.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
