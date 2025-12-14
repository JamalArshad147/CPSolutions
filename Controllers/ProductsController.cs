using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;
using System.Web.Services.Description;

namespace CPSolutions.Controllers
{
    public class ProductsController : Controller
    {
        private readonly CPSDBEntities db = new CPSDBEntities();

        // GET: Products
        public ActionResult Index()
        {
            int id = LoginViewModel.GetUserId(User.Identity.Name);
            string userRole = LoginViewModel.GetUserRole(User.Identity.Name);

            IEnumerable<Product> products;
            if (userRole == "Supplier")
            {
                products = db.Product.Include(p => p.Users).Where(x => x.SupplierId == id).ToList();
                return PartialView(products);
            }

            products = db.Product.Include(p => p.Users).ToList();
            return PartialView(products);
        }

        [HttpPost]
        public JsonResult SendContract(int productId)
        {
            var product = db.Product.Include(p => p.Users).FirstOrDefault(p => p.ProductId == productId);

            if (product == null)
            {
                return Json("Product not Found!", JsonRequestBehavior.AllowGet);
            }

            Contract contract = new Contract()
            {
                EmployeeId = LoginViewModel.GetUserId(User.Identity.Name),
                SupplierId = product.SupplierId,
                ContractDetails = product.Description,
                ProductBidId = null,  
                Price = product.Price,
                Status = "Pending",
                CreatedAt = DateTime.Now.Date,
            };

            db.Contract.Add(contract);

            try
            {
                db.SaveChanges();
                return Json("Contract Sent!", JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json("Error sending contract!", JsonRequestBehavior.AllowGet);
            }
        }


        // GET: Products/Create
        public ActionResult Create()
        {
            return PartialView();
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Create(Product product)
        {
            if (ModelState.IsValid)
            {
                db.Product.Add(product);
                db.SaveChanges();

                return Json(true, JsonRequestBehavior.AllowGet);
            }

            return Json(false, JsonRequestBehavior.AllowGet);
        }

        // GET: Products/Edit/5
        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Product product = db.Product.Find(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            ViewBag.SupplierId = new SelectList(db.Users, "UserId", "Status", product.SupplierId);
            return PartialView(product);
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Edit(Product product)
        {
            if (ModelState.IsValid)
            {
                db.Entry(product).State = EntityState.Modified;
                db.SaveChanges();
                return Json("Updated successfully!", JsonRequestBehavior.AllowGet);
            }
            return Json("Not updated!", JsonRequestBehavior.AllowGet);
        }

        // GET: Products/Delete/5
        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Product product = db.Product.Find(id);
            if (product == null)
            {
                return HttpNotFound();
            }
            return PartialView(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Product product = db.Product.Find(id);
            if (ModelState.IsValid)
            {
                db.Product.Remove(product);
                db.SaveChanges();
                return Json("Deleted successfully!", JsonRequestBehavior.AllowGet);
            }
            return Json("Not Deleted!", JsonRequestBehavior.AllowGet);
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
