using System;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Http;
using System.Web.Mvc;
using System.Web.Routing;
using Nhom9_QuanLyVanPhongPham.Models;

namespace Nhom9_QuanLyVanPhongPham
{
    public class MvcApplication : HttpApplication
    {
        private const string ThongBaoThieuSchemaV2 =
            "Database chưa được cập nhật đầy đủ lên V2. Hãy chạy lại Database/QuanLyVanPhongPham.sql trong SSMS rồi tải lại trang.";
        private static volatile bool thieuSchemaV2;

        private sealed class LoiThieuSchemaV2 : InvalidOperationException
        {
            public LoiThieuSchemaV2() : base(ThongBaoThieuSchemaV2) { }
        }

        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            GlobalConfiguration.Configure(WebApiConfig.Register);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            thieuSchemaV2 = CoThieuSchemaV2();
        }

        protected void Application_BeginRequest()
        {
            if (!thieuSchemaV2 || LaYeuCauApiHoacAjax())
                return;

            // Kiểm tra lại để tải lại trang được ngay sau khi chạy script trong SSMS.
            if (!CoThieuSchemaV2())
            {
                thieuSchemaV2 = false;
                return;
            }

            Context.Items["DaXuLyLoi"] = true;
            Response.StatusCode = 500;
            Response.TrySkipIisCustomErrors = true;
            Response.ContentType = "text/plain";
            Response.Write(ThongBaoThieuSchemaV2);
            CompleteRequest();
        }

        private static bool CoThieuSchemaV2()
        {
            try
            {
                KiemTraSchemaV2();
                return false;
            }
            catch (LoiThieuSchemaV2)
            {
                // Nếu ngoại lệ thoát Application_Start, ASP.NET chỉ hiển thị trang 500 chung.
                return true;
            }
        }

        private static void KiemTraSchemaV2()
        {
            using (var db = new CuaHangDb())
            {
                int? duSchema;
                try
                {
                    duSchema = db.Database.SqlQuery<int?>(
                        @"SELECT CASE WHEN COL_LENGTH(N'dbo.SanPham', N'TenTimKiem') IS NOT NULL
                            AND COL_LENGTH(N'dbo.SanPham', N'ThuongHieu') IS NOT NULL
                            AND COL_LENGTH(N'dbo.SanPham', N'DonViTinh') IS NOT NULL
                            AND COL_LENGTH(N'dbo.SanPham', N'NgayTao') IS NOT NULL
                            AND COL_LENGTH(N'dbo.LoaiSanPham', N'ThuTu') IS NOT NULL
                            AND COL_LENGTH(N'dbo.TaiKhoan', N'CanDoiMatKhau') IS NOT NULL
                            AND OBJECT_ID(N'dbo.DatLaiMatKhau', N'U') IS NOT NULL
                            AND OBJECT_ID(N'dbo.YeuThich', N'U') IS NOT NULL
                            THEN 1 ELSE NULL END").FirstOrDefault();
                }
                catch (Exception ex) when (ex.GetBaseException() is SqlException)
                {
                    return;
                }

                if (!duSchema.HasValue)
                    throw new LoiThieuSchemaV2();
            }
        }

        protected void Application_Error(object sender, EventArgs e)
        {
            if (LaYeuCauApiHoacAjax())
                return;

            var loi = Server.GetLastError();
            var httpLoi = loi as HttpException;
            var ma = httpLoi != null ? httpLoi.GetHttpCode() : 500;
            if (ma != 403 && ma != 404)
                ma = 500;

            Server.ClearError();
            ChuyenDenTrangLoi(ma);
        }

        protected void Application_PostRequestHandlerExecute(object sender, EventArgs e)
        {
            HienThiTrangLoiTheoMaPhanHoi();
        }

        protected void Application_EndRequest(object sender, EventArgs e)
        {
            HienThiTrangLoiTheoMaPhanHoi();
        }

        private void HienThiTrangLoiTheoMaPhanHoi()
        {
            if (LaYeuCauApiHoacAjax())
                return;

            var ma = Response.StatusCode;
            if ((ma == 403 || ma == 404 || ma == 500) && !Context.Items.Contains("DaXuLyLoi"))
                ChuyenDenTrangLoi(ma);
        }

        private bool LaYeuCauApiHoacAjax()
        {
            var path = Request.AppRelativeCurrentExecutionFilePath;
            if (!string.IsNullOrEmpty(path) && path.StartsWith("~/api/", StringComparison.OrdinalIgnoreCase))
                return true;

            return new HttpRequestWrapper(Request).IsAjaxRequest();
        }

        private void ChuyenDenTrangLoi(int maTrangThai)
        {
            if (Context.Items.Contains("DaXuLyLoi"))
                return;

            Context.Items["DaXuLyLoi"] = true;
            Response.Clear();
            Response.TrySkipIisCustomErrors = true;

            var action = maTrangThai == 403
                ? "KhongCoQuyen"
                : (maTrangThai == 404 ? "KhongTimThay" : "LoiHeThong");

            Server.TransferRequest(VirtualPathUtility.ToAbsolute("~/Loi/" + action), false);
        }
    }
}
