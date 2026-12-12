using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Mail;
using System.Text;
using System.Web.Hosting;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    internal static class GuiThuService
    {
        public static string CauHinh(string khoa) => ConfigurationManager.AppSettings["Smtp." + khoa];

        public static void GuiDatLaiMatKhau(string email, string lienKet)
        {
            var noiDung = "Dùng liên kết sau để đặt lại mật khẩu trong 30 phút:\r\n" + lienKet;
            var host = CauHinh("Host");
            if (string.IsNullOrWhiteSpace(host))
            {
                var thuMuc = HostingEnvironment.MapPath("~/App_Data/ThuDaGui");
                Directory.CreateDirectory(thuMuc);
                var ten = DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff") + "-" + Guid.NewGuid().ToString("N") + ".txt";
                File.WriteAllText(Path.Combine(thuMuc, ten), "Đến: " + email + "\r\n" + noiDung, Encoding.UTF8);
                return;
            }
            using (var thu = new MailMessage(CauHinh("From"), email, "Đặt lại mật khẩu", noiDung))
            using (var smtp = new SmtpClient(host, int.TryParse(CauHinh("Port"), out var cong) ? cong : 587))
            {
                smtp.EnableSsl = bool.TryParse(CauHinh("EnableSsl"), out var ssl) && ssl;
                if (!string.IsNullOrWhiteSpace(CauHinh("User")))
                    smtp.Credentials = new NetworkCredential(CauHinh("User"), CauHinh("Password"));
                smtp.Send(thu);
            }
        }
    }
}
