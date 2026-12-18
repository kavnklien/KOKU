using System.ComponentModel.DataAnnotations;

namespace ANQS.COMP019.Web.Models
{
    public class LoginViewModel
    {
        [Required(ErrorMessage = "Please enter your Student Number.")]
        [Display(Name = "Student Number")]
        public string StudentNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter your password.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}