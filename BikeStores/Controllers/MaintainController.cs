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
    public class MaintainController : Controller
    {
        private readonly BikeStoresEntities _context = new BikeStoresEntities();

        // ========================= MAIN VIEW =========================
        public async Task<ActionResult> Index(int? staffPage, int? customerPage, int? productPage)
        {
            // Preload data for dropdowns
            ViewBag.StoreOptions = await _context.stores.ToListAsync();
            ViewBag.ManagerOptions = await _context.staffs
                .Select(m => new ManagerViewModel
                {
                    StaffId = m.staff_id,
                    Name = m.first_name + " " + m.last_name
                }).ToListAsync();
            ViewBag.BrandOptions = await _context.brands.ToListAsync();
            ViewBag.CategoryOptions = await _context.categories.ToListAsync();

            // Pagination defaults
            int staffSize = 5, customerSize = 5, productSize = 10;
            int staffPageNo = staffPage ?? 1;
            int customerPageNo = customerPage ?? 1;
            int productPageNo = productPage ?? 1;

            // ViewModel aggregation
            var homeVm = new HomeViewModel
            {
                Staffs = await FetchStaffAsync(),
                Customers = await FetchCustomersAsync(),
                Products = await FetchProductsAsync()
            };


            ViewBag.StaffPaged = homeVm.Staffs.ToPagedList(staffPageNo, staffSize);
            ViewBag.CustomerPaged = homeVm.Customers.ToPagedList(customerPageNo, customerSize);
            ViewBag.ProductPaged = homeVm.Products.ToPagedList(productPageNo, productSize);

            return View(homeVm);
        }

        // ========================= STAFF METHODS =========================
        private async Task<List<StaffVM>> FetchStaffAsync()
        {
            var staffRecords = await _context.staffs.Include(s => s.store).ToListAsync();
            var result = new List<StaffVM>();

            foreach (var staff in staffRecords)
            {
                var managerFullName = staff.manager_id.HasValue
                    ? await _context.staffs
                        .Where(m => m.staff_id == staff.manager_id.Value)
                        .Select(m => m.first_name + " " + m.last_name)
                        .FirstOrDefaultAsync() ?? "N/A"
                    : "N/A";

                result.Add(new StaffVM
                {
                    Id = staff.staff_id,
                    FirstName = staff.first_name,
                    LastName = staff.last_name,
                    Email = staff.email,
                    Phone = staff.phone,
                    IsActive = staff.active == 1,
                    StoreId = staff.store_id,
                    StoreName = staff.store.store_name,
                    ManagerId = staff.manager_id,
                    ManagerName = managerFullName
                });
            }
            return result;
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateStaff(StaffVM vm)
        {
            try
            {
                var staff = await _context.staffs.FindAsync(vm.Id);
                if (staff == null)
                {
                    TempData["Error"] = "The selected staff record no longer exists.";
                    return RedirectToAction("Index");
                }

                staff.first_name = vm.FirstName;
                staff.last_name = vm.LastName;
                staff.email = vm.Email;
                staff.phone = vm.Phone;
                staff.store_id = (short)vm.StoreId;
                staff.manager_id = vm.ManagerId;
                staff.active = vm.IsActive ? (byte)1 : (byte)0;

                await _context.SaveChangesAsync();
                TempData["Success"] = "Staff details were successfully updated.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Failed to update staff: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteStaff(int id)
        {
            try
            {
                var entity = await _context.staffs.FindAsync(id);
                if (entity == null)
                {
                    TempData["Error"] = "Staff member not found.";
                    return RedirectToAction("Index");
                }

                _context.staffs.Remove(entity);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Staff removed successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error removing staff: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        // ========================= CUSTOMER METHODS =========================
        private async Task<List<CustomerVM>> FetchCustomersAsync()
        {
            return await _context.customers
                .Select(c => new CustomerVM
                {
                    Id = c.customer_id,
                    FirstName = c.first_name,
                    LastName = c.last_name,
                    Phone = c.phone,
                    Email = c.email,
                    Street = c.street,
                    City = c.city,
                    State = c.state,
                    ZipCode = c.zip_code
                })
                .ToListAsync();
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateCustomer(CustomerVM vm)
        {
            try
            {
                var record = await _context.customers.FindAsync(vm.Id);
                if (record == null)
                {
                    TempData["Error"] = "Customer not found.";
                    return RedirectToAction("Index");
                }

                record.first_name = vm.FirstName;
                record.last_name = vm.LastName;
                record.phone = vm.Phone;
                record.email = vm.Email;
                record.street = vm.Street;
                record.city = vm.City;
                record.state = vm.State;
                record.zip_code = vm.ZipCode;

                await _context.SaveChangesAsync();
                TempData["Success"] = "Customer details updated successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating customer: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteCustomer(int id)
        {
            try
            {
                var entity = await _context.customers.FindAsync(id);
                if (entity == null)
                {
                    TempData["Error"] = "Customer not found.";
                    return RedirectToAction("Index");
                }

                _context.customers.Remove(entity);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Customer removed successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error removing customer: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        // ========================= PRODUCT METHODS =========================
        private async Task<List<ProductVM>> FetchProductsAsync()
        {
            var items = await _context.products
                .Include(p => p.brand)
                .Include(p => p.category)
                .Select(p => new ProductVM
                {
                    Id = p.product_id,
                    Name = p.product_name,
                    BrandId = p.brand_id,
                    Brand = p.brand.brand_name,
                    CategoryId = p.category_id,
                    Category = p.category.category_name,
                    ModelYear = p.model_year,
                    Price = p.list_price
                })
                .ToListAsync();

            items.ForEach(p => p.ImagePath = ResolveBrandImage(p.Brand));
            return items;
        }

        private string ResolveBrandImage(string brand)
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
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
            return map.TryGetValue(brand ?? "", out var path)
                ? path
                : "~/Bikes_Images/Electra_Cruiser.jpeg";
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> UpdateProduct(ProductVM vm)
        {
            try
            {
                var record = await _context.products.FindAsync(vm.Id);
                if (record == null)
                {
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction("Index");
                }

                record.product_name = vm.Name;
                record.brand_id = vm.BrandId;
                record.category_id = vm.CategoryId;
                record.model_year = (short)vm.ModelYear;
                record.list_price = vm.Price;

                await _context.SaveChangesAsync();
                TempData["Success"] = "Product updated successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error updating product: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<ActionResult> DeleteProduct(int id)
        {
            try
            {
                var record = await _context.products.FindAsync(id);
                if (record == null)
                {
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction("Index");
                }

                _context.products.Remove(record);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Product deleted successfully.";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting product: " + ex.Message;
            }
            return RedirectToAction("Index");
        }

        // ========================= DISPOSE =========================
        protected override void Dispose(bool disposing)
        {
            if (disposing) _context.Dispose();
            base.Dispose(disposing);
        }
    }
}
