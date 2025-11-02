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
    public class CustomersController : Controller
    {
        private readonly BikeStoresEntities db = new BikeStoresEntities();

        // GET: Customers/Create (for modal)
        public ActionResult Create()
        {
            return PartialView(); 
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Create(customer c)
        {
            if (ModelState.IsValid)
            {
                db.customers.Add(c);
                await db.SaveChangesAsync();
                return RedirectToAction("Index", "Home");
            }
            return PartialView(c);
        }

        // GET: Customers/Edit/5 (if you open as full page)
        public async Task<ActionResult> Edit(int id)
        {
            var c = await db.customers.FindAsync(id);
            if (c == null) return HttpNotFound();
            return View(c);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> Edit(customer c)
        {
            if (ModelState.IsValid)
            {
                db.Entry(c).State = EntityState.Modified;
                await db.SaveChangesAsync();
                return RedirectToAction("Index", "Home");
            }
            return View(c);
        }
    

        // GET: customers/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            customer customer = db.customers.Find(id);
            if (customer == null)
            {
                return HttpNotFound();
            }
            return View(customer);
        }

        // POST: customers/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            customer customer = db.customers.Find(id);
            db.customers.Remove(customer);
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
