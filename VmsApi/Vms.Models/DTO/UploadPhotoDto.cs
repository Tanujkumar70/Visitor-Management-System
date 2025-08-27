using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Vms.Models.DTO
{
    public class UploadPhotoDto
    {
        public int VisitorId { get; set; }
        public string PhotoBase64 { get; set; }
    }
}
