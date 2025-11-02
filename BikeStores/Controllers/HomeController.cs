using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Mvc;
using BikeStores.Models;
using BikeStores.ViewModels;
using PagedList;

namespace BikeStores.Controllers
{
    public class HomeController : Controller
    {
        private readonly BikeStoresEntities db = new BikeStoresEntities();

        public async Task<ActionResult> Index(
            int staffPage = 1,
            int customerPage = 1,
            int productPage = 1,
            int? brandId = null,
            int? categoryId = null)
        {
            const int pageSize = 5;

            // STAFF (with pagination)
            var staffQuery = db.staffs
                .Include(s => s.store)
                .Include(s => s.staff1)
                .Select(s => new StaffVM
                {
                    Id = s.staff_id,
                    FirstName = s.first_name,
                    LastName = s.last_name,
                    Email = s.email,
                    Phone = s.phone,
                    StoreName = s.store != null ? s.store.store_name : "—",
                    ManagerName = s.staff1 != null ? s.staff1.first_name + " " + s.staff1.last_name : "—"
                })
                .OrderBy(s => s.Id);

            var staffPaged = staffQuery.ToPagedList(staffPage, pageSize);

            // CUSTOMERS
            var customerQuery = db.customers
                .OrderBy(c => c.customer_id)
                .Select(c => new CustomerVM
                {
                    Id = c.customer_id,
                    FirstName = c.first_name,
                    LastName = c.last_name,
                    Email = c.email,
                    Phone = c.phone,
                    City = c.city,
                    State = c.state,
                    ZipCode = c.zip_code
                });

            var customerPaged = customerQuery.ToPagedList(customerPage, pageSize);

            // PRODUCTS - WITH FILTERING
            var productQuery = db.products
                .Include(p => p.brand)
                .Include(p => p.category)
                .AsQueryable();

            // Apply brand filter if selected
            if (brandId.HasValue)
            {
                productQuery = productQuery.Where(p => p.brand_id == brandId.Value);
            }

            // Apply category filter if selected
            if (categoryId.HasValue)
            {
                productQuery = productQuery.Where(p => p.category_id == categoryId.Value);
            }

            var productList = await productQuery
                .OrderBy(p => p.product_name)
                .ToListAsync();

            var productMapped = productList
                .Select(p => new ProductVM
                {
                    Id = p.product_id,
                    Name = p.product_name,
                    Brand = p.brand.brand_name,
                    Category = p.category.category_name,
                    ModelYear = p.model_year,
                    Price = p.list_price,
                    ImagePath = GetBrandImagePath(p.brand.brand_name)
                });

            var productPaged = productMapped.ToPagedList(productPage, pageSize);

            var model = new HomeIndexVM
            {
                StaffPaged = staffPaged,
                CustomersPaged = customerPaged,
                ProductsPaged = productPaged
            };

            // Pass filter values back to view
            ViewBag.CurrentBrandId = brandId;
            ViewBag.CurrentCategoryId = categoryId;

            ViewBag.Brands = new SelectList(
                await db.brands.OrderBy(b => b.brand_name).ToListAsync(),
                "brand_id",
                "brand_name",
                brandId);

            ViewBag.Categories = new SelectList(
                await db.categories.OrderBy(c => c.category_name).ToListAsync(),
                "category_id",
                "category_name",
                categoryId);

            ViewBag.StoreList = new SelectList(await db.stores
                .OrderBy(s => s.store_name)
                .ToListAsync(), "store_id", "store_name");

            ViewBag.ManagerList = new SelectList(await db.staffs
                .OrderBy(m => m.first_name)
                .Select(m => new
                {
                    staff_id = m.staff_id,
                    FullName = m.first_name + " " + m.last_name
                })
                .ToListAsync(), "staff_id", "FullName");

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateStaff(StaffVM vm)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Invalid staff information. Please check your inputs.";
                    return RedirectToAction("Index");
                }

                var newStaff = new staff
                {
                    first_name = vm.FirstName,
                    last_name = vm.LastName,
                    email = vm.Email,
                    phone = vm.Phone,
                    store_id = vm.StoreId,
                    manager_id = vm.ManagerId,
                    active = 1,
                };

                db.staffs.Add(newStaff);
                await db.SaveChangesAsync();

                TempData["Success"] = "New staff member added successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error adding staff: " + ex.Message;
            }

            return RedirectToAction("Index");
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> CreateCustomer(CustomerVM vm)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Invalid customer information. Please check your inputs.";
                    return RedirectToAction("Index");
                }

                var newCustomer = new customer
                {
                    first_name = vm.FirstName,
                    last_name = vm.LastName,
                    email = vm.Email,
                    phone = vm.Phone,
                    street = vm.Street,
                    city = vm.City,
                    state = vm.State,
                    zip_code = vm.ZipCode
                };

                db.customers.Add(newCustomer);
                await db.SaveChangesAsync();

                TempData["Success"] = "New customer added successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error adding customer: " + ex.Message;
            }

            return RedirectToAction("Index");
        }



        // Helper method to resolve correct brand image path
        private string GetBrandImagePath(string brandName)
        {
            if (string.IsNullOrEmpty(brandName))
                return Url.Content("~/Bikes_Images/Electra_Cruiser.jpeg");

            var imageMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Electra", "~/Bikes_Images/Electra_Cruiser.jpeg" },
                { "Haro", "~/Bikes_Images/Haro_Bikes1.jpeg" },
                { "Heller", "~/Bikes_Images/Heller_bike1.jpeg" },
                { "Pure Cycles", "~/Bikes_Images/Pure_Cycles1.jpeg" },
                { "Ritchey", "~/Bikes_Images/Ritchey_bike2.jpeg" },
                { "Strider", "~/Bikes_Images/Strider_balance_bike1.jpeg" },
                { "Sun Bicycles", "~/Bikes_Images/Sun_bicycles_retro.jpeg" },
                { "Surly", "~/Bikes_Images/Surly_bike.jpeg" },
                { "Trek", "~/Bikes_Images/Trek_Marlin_bike.jpeg" }
            };

            return Url.Content(imageMap.ContainsKey(brandName)
                ? imageMap[brandName]
                : "~/Bikes_Images/Electra_Cruiser.jpeg");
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