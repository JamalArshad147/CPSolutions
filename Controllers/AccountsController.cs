using CPSolutions.Models;
using System.Linq;
using System.Web.Mvc;
using System.Web.Security;

namespace CPSolutions.Controllers
{
    [AllowAnonymous]
    public class AccountsController : Controller
    {
        readonly CPSDBEntities entities = new CPSDBEntities();

        public ActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public ActionResult Login(LoginViewModel loginViewModel)
        {

            // Retrieving the individual record of the user according to the login info
            Users user = entities.Users.FirstOrDefault(x => x.Email == loginViewModel.Email && x.Password == loginViewModel.Password);
            if (user != null && user.Status == "Active")
            {
                // set that user is logged in 
                FormsAuthentication.SetAuthCookie(user.Email, false);
                return RedirectToAction("Index", "Home");
            }
            else
            {
                ViewBag.Deleted = "Status: " + "Deleted";
            }


            return View();
        }

        public ActionResult Logout()
        {
            FormsAuthentication.SignOut();
            Session.Clear();

            return RedirectToAction("Login");
        }

    }
}