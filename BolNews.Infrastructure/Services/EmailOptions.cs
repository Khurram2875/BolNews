using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BolNews.Infrastructure.Services
{
    public class EmailOptions
    {
        public string SmtpHost { get; set; } = string.Empty;

        public int SmtpPort { get; set; } = 587;

        public string SmtpUsername { get; set; } = string.Empty;

        public string SmtpPassword { get; set; } = string.Empty;

        public string FromEmail { get; set; } = string.Empty;

        public string FromName { get; set; } = "Newsroom";

        public bool EnableSsl { get; set; } = true;

        /// <summary>Explicit SMTP transport security; null preserves the legacy EnableSsl behavior.</summary>
        public BolNews.Domain.Entities.SmtpSecurityMode? SecurityMode { get; set; }

        public string PublicBaseUrl { get; set; } = string.Empty;
    }
}
