using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using VendingSystems.Models;


var builder = WebApplication.CreateBuilder(args);

// Настройка URL
builder.WebHost.UseUrls("http://localhost:5000", "http://0.0.0.0:5000");

// Добавление сервисов
builder.Services.AddControllers();



// База данных
builder.Services.AddDbContext<VendingContext>(options =>
    options.UseNpgsql("Host=127.0.0.1;Username=postgres;Password=1;Database=Vending"));

// JWT Authentication
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = "VendingSystems",
            ValidAudience = "VendingSystemsClient",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes("your_super_secret_key_here_min_32_chars_long_12345"))
        };
    });

// CORS - доверие моего апи
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
            .AllowAnyMethod()
            .AllowAnyHeader();
    });
});

var app = builder.Build();

// Конфигурация pipeline 


app.UseCors("AllowAll");     // 1. CORS - разрешает кросс-доменные запросы
app.UseAuthentication();     // 2. Аутентификация - проверяет JWT токен
app.UseAuthorization();      // 3. Авторизация - проверяет права доступа
app.MapControllers();        // 4. Контроллеры - обрабатывает бизнес-логику

// Minimal API endpoints

// Главная страница с документацией
app.MapGet("/", () => @"
<html>
<head>
    <title>Vending API</title>
    <style>
        body { font-family: Arial, sans-serif; margin: 40px; }
        h1 { color: #333; }
        .endpoint { background: #f5f5f5; padding: 10px; margin: 10px 0; border-left: 4px solid #007acc; }
        .method { font-weight: bold; color: #007acc; }
    </style>
</head>
<body>
    <h1>🚀 Vending API</h1>
    <p>API для управления вендинговыми аппаратами</p>
    
    <h2>📋 Endpoints:</h2>
    
    <div class='endpoint'>
        <span class='method'>POST</span> <b>/api/auth/login</b><br>
        <em>Аутентификация пользователя</em>
    </div>
    
    <div class='endpoint'>
        <span class='method'>GET</span> <b>/api/machines</b><br>
        <em>Получить все торговые аппараты</em>
    </div>
    
    <div class='endpoint'>
        <span class='method'>GET</span> <b>/api/machines/{id}</b><br>
        <em>Получить аппарат по ID</em>
    </div>
    
    <div class='endpoint'>
        <span class='method'>POST</span> <b>/api/machines</b><br>
        <em>Создать новый аппарат</em>
    </div>
    
    <div class='endpoint'>
        <span class='method'>GET</span> <b>/api/machines/monitor</b><br>
        <em>Мониторинг аппаратов (онлайн статус, деньги, запасы)</em>
    </div>
    
    <div class='endpoint'>
        <span class='method'>GET</span> <b>/api/products</b><br>
        <em>Получить все товары</em>
    </div>
    
    <h2>🛠️ Тестирование:</h2>
    <p>Используйте Postman, curl или любой другой HTTP-клиент для тестирования API</p>
    
    <h2>📞 Примеры:</h2>
    <pre>
// Получить все аппараты
curl -X GET http://localhost:5000/api/machines

// Создать аппарат
curl -X POST http://localhost:5000/api/machines \
  -H ""Content-Type: application/json"" \
  -d '{
    ""serialNumber"": ""TEST001"",
    ""inventoryNumber"": ""INV001"", 
    ""typeId"": 1,
    ""manufacturerId"": 1,
    ""model"": ""Test Model"",
    ""location"": ""Test Location"",
    ""productionDate"": ""2024-01-01"",
    ""commissioningDate"": ""2024-01-02"",
    ""productionCountry"": ""Russia"",
    ""status"": ""Работает""
  }'
    </pre>
</body>
</html>");

// Аутентификация
app.MapPost("/api/auth/login", async (LoginRequest request, VendingContext context) =>
{
    var user = await context.Users.FirstOrDefaultAsync(u => u.Email == request.Email && u.IsActive == true);
    if (user == null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        return Results.Unauthorized();

    var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes("your_super_secret_key_here_min_32_chars_long_12345"));
    var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

    var token = new JwtSecurityToken(
        issuer: "VendingSystems",
        audience: "VendingSystemsClient",
        claims: new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role ?? "user")
        },
        expires: DateTime.UtcNow.AddHours(24),
        signingCredentials: creds);

    var tokenString = new JwtSecurityTokenHandler().WriteToken(token);

    return Results.Ok(new
    {
        Token = tokenString,
        User = new
        {
            user.UserId,
            user.FullName,
            user.Email,
            user.Phone,
            user.Role,
            user.Specialization
        },
        Expires = DateTime.UtcNow.AddHours(24)
    });
});

// Машины
app.MapGet("/api/machines", async (VendingContext context) =>
{
    var machines = await context.VendingMachines
        .Include(m => m.Type)
        .Include(m => m.Manufacturer)
        .Select(m => new
        {
            m.MachineId,
            m.SerialNumber,
            m.InventoryNumber,
            m.Model,
            m.Location,
            m.Status,
            m.TotalRevenue,
            TypeName = m.Type.TypeName,
            ManufacturerName = m.Manufacturer.Name,
            m.ProductionCountry
        })
        .ToListAsync();

    return Results.Ok(machines);
});

app.MapGet("/api/machines/{id}", async (int id, VendingContext context) =>
{
    var machine = await context.VendingMachines
        .Include(m => m.Type)
        .Include(m => m.Manufacturer)
        .Where(m => m.MachineId == id)
        .Select(m => new
        {
            m.MachineId,
            m.SerialNumber,
            m.InventoryNumber,
            m.Model,
            m.Location,
            m.Status,
            m.TotalRevenue,
            TypeName = m.Type.TypeName,
            ManufacturerName = m.Manufacturer.Name,
            m.ProductionCountry,
            m.ProductionDate,
            m.CommissioningDate,
            m.LastVerificationDate,
            m.VerificationInterval,
            m.ResourceHours,
            m.NextMaintenanceDate,
            m.ServiceTime,
            m.InventoryDate,
            m.LastVerificationEmployee
        })
        .FirstOrDefaultAsync();

    if (machine == null)
        return Results.NotFound(new { message = "Торговый аппарат не найден" });

    return Results.Ok(machine);
});

app.MapPost("/api/machines", async (CreateMachineRequest request, VendingContext context) =>
{
    var existingSerial = await context.VendingMachines
        .AnyAsync(m => m.SerialNumber == request.SerialNumber);
    if (existingSerial)
        return Results.Conflict(new { message = "ТА с таким серийным номером уже существует" });

    var existingInventory = await context.VendingMachines
        .AnyAsync(m => m.InventoryNumber == request.InventoryNumber);
    if (existingInventory)
        return Results.Conflict(new { message = "ТА с таким инвентарным номером уже существует" });

    var machine = new VendingMachine
    {
        SerialNumber = request.SerialNumber,
        InventoryNumber = request.InventoryNumber,
        TypeId = request.TypeId,
        ManufacturerId = request.ManufacturerId,
        Model = request.Model,
        Location = request.Location,
        ProductionDate = request.ProductionDate,
        CommissioningDate = request.CommissioningDate,
        LastVerificationDate = request.LastVerificationDate,
        VerificationInterval = request.VerificationInterval,
        ResourceHours = request.ResourceHours,
        NextMaintenanceDate = request.NextMaintenanceDate,
        ServiceTime = request.ServiceTime,
        Status = request.Status ?? "Работает",
        ProductionCountry = request.ProductionCountry,
        InventoryDate = request.InventoryDate,
        LastVerificationEmployee = request.LastVerificationEmployee,
        TotalRevenue = 0,
        CreatedAt = DateTime.UtcNow
    };

    context.VendingMachines.Add(machine);
    await context.SaveChangesAsync();

    return Results.Created($"/api/machines/{machine.MachineId}", new
    {
        machine.MachineId,
        machine.SerialNumber,
        machine.InventoryNumber,
        machine.Model,
        machine.Location,
        machine.Status
    });
});

// Мониторинг
app.MapGet("/api/machines/monitor", async (VendingContext context) =>
{
    var machines = await context.VendingMachines.ToListAsync();
    var random = new Random();
    
    var monitorData = machines.Select(m => new
    {
        m.MachineId,
        m.SerialNumber,
        m.Location,
        m.Status,
        ConnectionStatus = random.Next(0, 100) > 20 ? "Online" : "Offline",
        CashAmount = random.Next(100, 5000),
        StockLevel = random.Next(10, 100),
        LastUpdate = DateTime.UtcNow
    }).ToList();

    return Results.Ok(monitorData);
});

// Продукты
app.MapGet("/api/products", async (VendingContext context) =>
{
    var products = await context.Products
        .Where(p => p.IsActive == true)
        .Select(p => new
        {
            p.ProductId,
            p.Name,
            p.Description,
            p.Category,
            p.Price,
            p.CostPrice,
            p.Barcode,
            p.MinStockLevel,
            p.SalesTendency,
            p.IsActive
        })
        .ToListAsync();

    return Results.Ok(products);
});

Console.WriteLine("🚀 Application starting...");
Console.WriteLine("📚 Open in browser: http://localhost:5000");
Console.WriteLine("🔗 API Base URL: http://localhost:5000/api");

app.Run();

public class LoginRequest
{
    public string Email { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class CreateMachineRequest
{
    public string SerialNumber { get; set; } = string.Empty;
    public string InventoryNumber { get; set; } = string.Empty;
    public int TypeId { get; set; }
    public int ManufacturerId { get; set; }
    public string Model { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public DateOnly ProductionDate { get; set; }
    public DateOnly CommissioningDate { get; set; }
    public DateOnly? LastVerificationDate { get; set; }
    public int? VerificationInterval { get; set; }
    public int? ResourceHours { get; set; }
    public DateOnly? NextMaintenanceDate { get; set; }
    public int? ServiceTime { get; set; }
    public string Status { get; set; } = "Работает";
    public string ProductionCountry { get; set; } = string.Empty;
    public DateOnly? InventoryDate { get; set; }
    public int? LastVerificationEmployee { get; set; }
}

public class CreateProductRequest
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public decimal? CostPrice { get; set; }
    public string Barcode { get; set; } = string.Empty;
    public int? MinStockLevel { get; set; }
    public decimal? SalesTendency { get; set; }
}