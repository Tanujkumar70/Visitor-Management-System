using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    public class LoginRequestDto
    {
        [Required]
        [StringLength(50)] // Assuming EmployeeID has a max length
        public string EmployeeId { get; set; }

        [Required]
        public string Password { get; set; }

        [Required]
        public string Captcha { get; set; }
    }
}
