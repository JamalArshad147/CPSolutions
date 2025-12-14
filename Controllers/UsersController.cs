using CPSolutions.Models;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Net;
using System.Web.Mvc;

namespace CPSolutions.Controllers
{
    public class UsersController : Controller
    {
        private readonly CPSDBEntities db = new CPSDBEntities();

        // GET: Users
        public ActionResult Index()
        {

            var users = db.Users;
            return PartialView(users.ToList());

        }

        public ActionResult Create()
        {

            ViewBag.ListForStatus = new List<String>() { "Active", "Deleted" };
            ViewBag.ListForGender = new List<String>() { "Male", "Female", "Other" };
            ViewBag.ListForRole = new List<String>() { "Admin", "Employee", "Supplier" };
            return PartialView();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Create(Users user)
        {
            if (ModelState.IsValid)
            {
                user.CreatedAt = DateTime.Now;
                db.Users.Add(user);
                db.SaveChanges();

                return Json(true, JsonRequestBehavior.AllowGet);
            }

            return Json(false, JsonRequestBehavior.AllowGet);
        }

        public ActionResult Edit(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Users users = db.Users.Find(id);
            if (users == null)
            {
                return HttpNotFound();
            }

            ViewBag.ListForStatus = new List<String>() { "Active", "Deleted" };
            ViewBag.ListForGender = new List<String>() { "Male", "Female", "Other" };
            ViewBag.ListForRole = new List<String>() { "Admin", "Employee", "Supplier" };
            return PartialView(users);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public JsonResult Edit(Users users)
        {
            if (ModelState.IsValid)
            {
                users.CreatedAt = DateTime.Now;
                db.Entry(users).State = EntityState.Modified;
                db.SaveChanges();
                return Json("Submitted Successfully!", JsonRequestBehavior.AllowGet);
            }
            return Json("Not Submitted!", JsonRequestBehavior.AllowGet);
        }

        public ActionResult Delete(int? id)
        {
            if (id == null)
            {
                return new HttpStatusCodeResult(HttpStatusCode.BadRequest);
            }
            Users users = db.Users.Find(id);
            if (users == null)
            {
                return HttpNotFound();
            }
            return PartialView(users);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public ActionResult DeleteConfirmed(int id)
        {
            Users users = db.Users.Find(id);
            db.Users.Remove(users);
            db.SaveChanges();
            return Json(true, JsonRequestBehavior.AllowGet);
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
