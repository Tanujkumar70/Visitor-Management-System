using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models
{
    public class Token
    {
        public string TokenId { get; set; }
        public int EmployeeId { get; set; }
        public DateTime ExpiryDate { get; set; }
    }
}
