using BikeStores.Models;
using PagedList;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;



namespace BikeStores.ViewModels
{
    public class HomeViewModel
    {
        public List<StaffVM> Staffs { get; set; }
        public List<CustomerVM> Customers { get; set; }
        public List<ProductVM> Products { get; set; }

        public List<brand> Brands { get; set; }
        public List<category> Categories { get; set; }

        public int StaffPage { get; set; }
        public int CustomerPage { get; set; }
        public int ProductPage { get; set; }

        public int StaffTotalPages { get; set; }
        public int CustomerTotalPages { get; set; }
        public int ProductTotalPages { get; set; }

        public int? BrandId { get; set; }
        public int? CategoryId { get; set; }
    }

    public class ManagerViewModel
    {
        public int StaffId { get; set; }
        public string Name { get; set; }
    }

    public class HomeIndexVM
    {
        public IPagedList<StaffVM> StaffPaged { get; set; }
        public IPagedList<CustomerVM> CustomersPaged { get; set; }
        public IPagedList<ProductVM> ProductsPaged { get; set; }

        public int StoreId { get; set; }
        public int ManagerId { get; set; }

        public IEnumerable<StaffVM> Staff => StaffPaged?.AsEnumerable() ?? Enumerable.Empty<StaffVM>();
        public IEnumerable<CustomerVM> Customers => CustomersPaged?.AsEnumerable() ?? Enumerable.Empty<CustomerVM>();
        public IEnumerable<ProductVM> Products => ProductsPaged?.AsEnumerable() ?? Enumerable.Empty<ProductVM>();
    }

    public class MaintainViewModel
    {
        public IPagedList<StaffVM> StaffPaged { get; set; }
        public IPagedList<customer> CustomerPaged { get; set; }
        public IPagedList<ProductVM> ProductPaged { get; set; }

        public IEnumerable<string> CustomerCities { get; set; }
        public IEnumerable<string> ProductBrands { get; set; }
    }


    // HOME
    public class StaffVM
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        public string StoreName { get; set; }
        public string ManagerName { get; set; }
        public int StoreId { get; set; }
        public int? ManagerId { get; set; }
        public bool IsActive { get; set; }
    }


    public class CustomerVM { public int Id { get; set; } public string FirstName { get; set; } public string LastName { get; set; } public string Email { get; set; } public string Phone { get; set; } public string City { get; set; } public string State { get; set; } public string ZipCode { get; set; } public string Street { get; set; } }
    public class ProductVM
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string Brand { get; set; }
        public string Category { get; set; }
        public int ModelYear { get; set; }
        public decimal Price { get; set; }
        public string ImagePath { get; set; }
        public int BrandId { get; set; }
        public int CategoryId { get; set; }
        public int ListPrice { get; set; }
    
    }

    public class StaffCreateVM { public string FirstName { get; set; } public string LastName { get; set; } public string Email { get; set; } public string Phone { get; set; } public int StoreId { get; set; } public int? ManagerId { get; set; } }
    public class CustomerCreateVM { public string FirstName { get; set; } public string LastName { get; set; } public string Email { get; set; } public string Phone { get; set; } public string Street { get; set; } public string City { get; set; } public string State { get; set; } public string ZipCode { get; set; } }
    public class ProductCreateVM { public string Name { get; set; } public int BrandId { get; set; } public int CategoryId { get; set; } public int ModelYear { get; set; } public decimal Price { get; set; } }

    // REPORTS
    public class ReportVM
    {
        public string ReportType { get; set; }
        public List<PopularRow> Popular { get; set; }
        public List<SalesRow> Sales { get; set; }
        public List<CustomerRow> Customers { get; set; }
        public List<StaffRow> Staffs { get; set; }
        public List<StoreRow> Stores { get; set; }
        public List<ArchiveItem> Archive { get; set; }
    }

    public class PopularRow { public string Product { get; set; } public string Brand { get; set; } public string Category { get; set; } public int Units { get; set; } public decimal Revenue { get; set; } }
    public class SalesRow { public System.DateTime Date { get; set; } public int Orders { get; set; } public int Quantity { get; set; } public decimal Revenue { get; set; } }
    public class CustomerRow { public string Name { get; set; } public string Email { get; set; } public int Orders { get; set; } public int Quantity { get; set; } public decimal Revenue { get; set; } }
    public class StaffRow { public string Name { get; set; } public string Email { get; set; } public int Sales { get; set; } public int Quantity { get; set; } public decimal Revenue { get; set; } }
    public class StoreRow { public string Store { get; set; } public string Location { get; set; } public int Orders { get; set; } public int Quantity { get; set; } public decimal Revenue { get; set; } }
    public class ArchiveItem { public string FileName { get; set; } public string Extension { get; set; } public System.DateTime Created { get; set; } public string Notes { get; set; } }


// ============== REPORT VIEW MODELS ==============

public class ReportViewModel
    {
        public PopularProductsReport PopularProducts { get; set; }
        public SalesByBrandReport SalesByBrand { get; set; }
        public MonthlyRevenueReport MonthlyRevenue { get; set; }
        public List<string> SavedFiles { get; set; }
    }

    // Report 1: Popular Products (PIE CHART)
    public class PopularProductsReport
    {
        public List<PopularProductVM> Data { get; set; }
        public string ChartType { get; set; } = "pie";
    }

    public class PopularProductVM
    {
        public string Product { get; set; }
        public int SalesCount { get; set; }
    }

    // Report 2: Sales by Brand (BAR CHART)
    public class SalesByBrandReport
    {
        public List<BrandSalesVM> Data { get; set; }
        public string ChartType { get; set; } = "bar";
    }

    public class BrandSalesVM
    {
        public string Brand { get; set; }
        public int TotalSales { get; set; }
        public decimal Revenue { get; set; }
    }

    // Report 3: Monthly Revenue (LINE CHART)
    public class MonthlyRevenueReport
    {
        public List<MonthlyRevenueVM> Data { get; set; }
        public string ChartType { get; set; } = "line";
    }

    public class MonthlyRevenueVM
    {
        public string Month { get; set; }
        public int Year { get; set; }
        public decimal Revenue { get; set; }
        public int OrderCount { get; set; }
    }


}