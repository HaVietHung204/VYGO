using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ChoThongMinh.Core.Data;

/// <summary>Chỉ dùng cho lệnh "dotnet ef migrations add"; không kết nối cơ sở dữ liệu.</summary>
public class DesignFactory : IDesignTimeDbContextFactory<AppDb>
{
    public AppDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<AppDb>().UseMySQL("Server=localhost;Database=design").Options);
}
