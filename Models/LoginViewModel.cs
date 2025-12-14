using System.ComponentModel.DataAnnotations;
using System.Linq;

namespace CPSolutions.Models
{
    public class LoginViewModel
    {
        private static CPSDBEntities db = new CPSDBEntities();


        [Required]
        [EmailAddress]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "Password must be at least 6 characters long.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        public string Password { get; set; }

        public static int GetUserId(string email)
        {
            Users user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                return 0;
            }
            else
            {
                return user.UserId;
            }
        }

        public static string GetUserName(string email)
        {
            Users user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                return "";
            }
            else
            {
                return user.Username;
            }
        }

        public static string GetUserRole(string email)
        {
            Users user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                return "";
            }
            else
            {
                return user.Role;
            };
        }


        public static string GetUserGender(string email)
        {
            Users user = db.Users.FirstOrDefault(u => u.Email == email);
            if (user == null)
            {
                return "";
            }
            else
            {
                return user.Gender;
            }
        }
    }

}