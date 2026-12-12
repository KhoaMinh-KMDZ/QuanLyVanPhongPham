using System;
using System.Security.Cryptography;

namespace Nhom9_QuanLyVanPhongPham.Services
{
    public static class MatKhau
    {
        private const int SoVong = 600000;
        private const int DoDaiSalt = 16;
        private const int DoDaiKhoa = 32;

        public static string Bam(string matKhau)
        {
            var salt = new byte[DoDaiSalt];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);

            using (var pbkdf2 = new Rfc2898DeriveBytes(matKhau, salt, SoVong, HashAlgorithmName.SHA256))
                return "pbkdf2-sha256$" + SoVong + "$" + Convert.ToBase64String(salt)
                    + "$" + Convert.ToBase64String(pbkdf2.GetBytes(DoDaiKhoa));
        }

        public static bool KiemTra(string matKhau, string maBam)
        {
            var phan = maBam.Split('$');
            if (phan.Length != 4 || phan[0] != "pbkdf2-sha256" || !int.TryParse(phan[1], out var soVong)
                || soVong < 100000 || soVong > 1000000)
                return false;

            try
            {
                var salt = Convert.FromBase64String(phan[2]);
                var khoaCu = Convert.FromBase64String(phan[3]);
                if (salt.Length != DoDaiSalt || khoaCu.Length != DoDaiKhoa)
                    return false;

                using (var pbkdf2 = new Rfc2898DeriveBytes(matKhau, salt, soVong, HashAlgorithmName.SHA256))
                {
                    var khoaMoi = pbkdf2.GetBytes(DoDaiKhoa);
                    var khac = 0;
                    for (var i = 0; i < DoDaiKhoa; i++)
                        khac |= khoaCu[i] ^ khoaMoi[i];
                    return khac == 0;
                }
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
