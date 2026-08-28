using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using System.Text;
using TicketApp.Server.Data;

var builder = WebApplication.CreateBuilder(args); builder.Services.AddControllers(); builder.Services.AddEndpointsApiExplorer(); var jwtKey = builder.Configuration["Jwt:Key"]; var jwtIssuer = builder.Configuration["Jwt:Issuer"]; var jwtAudience = builder.Configuration["Jwt:Audience"]; var defaultConnection = builder.Configuration.GetConnectionString("DefaultConnection"); if (string.IsNullOrWhiteSpace(jwtKey))

    throw new InvalidOperationException("JWT key is missing from configuration."); if (string.IsNullOrWhiteSpace(jwtIssuer))

    throw new InvalidOperationException("JWT issuer is missing from configuration."); if (string.IsNullOrWhiteSpace(jwtAudience))

    throw new InvalidOperationException("JWT audience is missing from configuration."); if (string.IsNullOrWhiteSpace(defaultConnection))

    throw new InvalidOperationException("DefaultConnection is missing from configuration."); builder.Services.Configure<ForwardedHeadersOptions>(options =>

    {

        options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

        options.KnownNetworks.Clear();

        options.KnownProxies.Clear();

    }); builder.Services

    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)

    .AddJwtBearer(options =>

    {

        options.TokenValidationParameters = new TokenValidationParameters

        {

            ValidateIssuer = true,

            ValidateAudience = true,

            ValidateLifetime = true,

            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,

            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

            ClockSkew = TimeSpan.Zero

        };

    }); builder.Services.AddAuthorization(); builder.Services.AddSwaggerGen(options =>

    {

        options.SwaggerDoc("v1", new OpenApiInfo

        {

            Title = "TicketApp API",

            Version = "v1"

        });



        options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme

        {

            In = ParameterLocation.Header,

            Description = "Paste the JWT token here.",

            Name = "Authorization",

            Type = SecuritySchemeType.Http,

            BearerFormat = "JWT",

            Scheme = "Bearer"

        });



        options.AddSecurityRequirement(document => new()

        {

            [new OpenApiSecuritySchemeReference("Bearer", document)] = []

        });

    }); builder.Services.AddDbContext<AppDbContext>(options =>

    options.UseNpgsql(defaultConnection)); var app = builder.Build(); using (var scope = app.Services.CreateScope())

{

    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    db.Database.Migrate();



    if (app.Environment.IsDevelopment())

        DbSeeder.Seed(db);

}
if (app.Environment.IsDevelopment())

{

    app.UseSwagger();

    app.UseSwaggerUI();

}
app.UseForwardedHeaders(); app.UseHttpsRedirection(); app.UseAuthentication(); app.UseAuthorization(); app.MapControllers(); app.Run();

