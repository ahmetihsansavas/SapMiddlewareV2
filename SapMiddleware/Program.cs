using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SapMiddleware.Helper;
using SapMiddleware.Mapping;
using SapMiddleware.Repositories;
using SapMiddleware.Services;
using System.IdentityModel.Tokens.Jwt;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddSingleton<DestinationHelper>(sp =>
{
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    var httpClient = httpClientFactory.CreateClient();

    // VCAP_SERVICES environment variable

    var configuration = sp.GetRequiredService<IConfiguration>();
    string vcapJson = @"
   {
      ""endpoints"": {
        ""portal-service"": ""https://portal-service.cfapps.eu10.hana.ondemand.com"",
        ""token-service"": ""https://portal-service.cfapps.eu10.hana.ondemand.com/bff/token""
      },
      ""fdc_app_host_id"": ""a02ae5f3-e3fa-461c-9937-305ac328dfcd"",
      ""forwardiastoken"": true,
      ""html5-apps-repo"": { ""app_host_id"": ""29d81118-0651-44fe-972a-7189c226d2c3,c33f0560-0c67-4dc1-b296-d578770b437b,ffa65076-099a-4d14-9a49-590607dca6e6,a02ae5f3-e3fa-461c-9937-305ac328dfcd"" },
      ""instance_id"": ""27ab4e3c-6e06-46ba-9823-319f5a788ac9"",
      ""saasregistryenabled"": true,
      ""sap.cloud.service"": ""com.sap.ui.portal"",
      ""sap.cloud.service.alias"": ""cp"",
      ""uaa"": {
        ""clientid"": ""sb-27ab4e3c-6e06-46ba-9823-319f5a788ac9!b590428|portal-cf-service!b3664"",
        ""clientsecret"": ""bde44d23-ac3e-4716-b3a4-b634ce869b22$8LV84sUDHTe0AT_cg5NoTMdLGaRd83Qm_tKJ2ASR_Gc="",
        ""url"": ""https://socar-cp-dev-dbs45lef.authentication.eu10.hana.ondemand.com"",
        ""identityzone"": ""socar-cp-dev-dbs45lef"",
        ""identityzoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""tenantmode"": ""dedicated"",
        ""sburl"": ""https://internal-xsuaa.authentication.eu10.hana.ondemand.com"",
        ""apiurl"": ""https://api.authentication.eu10.hana.ondemand.com"",
        ""verificationkey"": ""-----BEGIN PUBLIC KEY-----\nMIIBIjANBgkqhkiG9w0BAQEFAAOCAQ8AMIIBCgKCAQEAtyJ6ZgQ5cR+q/op/WZV7\neJNjUaqMZqHjiMQkkSIJPaWlFDEiQJeDRaqZBkv9As2ocuEk9GW8xC4998lD7az2\ncCva7HzLB1FJHtnGnh1LVYmr+JlAr6C28Rt9T0nobYBT3Z21lakIsOT8/je1BOtp\n1n+ttC+bZfw5gTH5eM0cHBv5JqeznFL5ghIOTgGMLyjGO1zbTmPvwUc0nGq1vPwl\nhKB4s/NGGu6lkaM7wuRA+Ue1soNXirtE4/tlxgt+Mw+W1kCToCiw+KPf5/0adsXR\nDd9Ol/nQ6PigdNwPRHC7JinlHrZ/YGNcrD0MuURu+YSblU4YRZaA+tItZ1s7zRza\nGwIDAQAB\n-----END PUBLIC KEY-----"",
        ""xsappname"": ""27ab4e3c-6e06-46ba-9823-319f5a788ac9!b590428|portal-cf-service!b3664"",
        ""subaccountid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""uaadomain"": ""authentication.eu10.hana.ondemand.com"",
        ""zoneid"": ""90fc6982-6771-4098-9b25-4f6dfbeab91b"",
        ""credential-type"": ""binding-secret"",
        ""serviceInstanceId"": ""27ab4e3c-6e06-46ba-9823-319f5a788ac9""
      },
  ""destination"": {
    ""URL"": ""http://svt232ccp0101.socar.local:44443"",
    ""ProxyType"": ""OnPremise"",
    ""Authentication"": ""BasicAuthentication"",
    ""User"": ""BTP_CPQ"",
    ""Password"": ""YourPasswordHere"",
    ""CloudConnectorLocationId"": ""CP_DEV""
  }
    
  }

";

    if (string.IsNullOrEmpty(vcapJson))
        throw new System.Exception("VCAP_SERVICES bulunamadı. Lokal test için JSON ekleyin.");

    return new DestinationHelper(httpClient, vcapJson);
});

builder.Services.AddScoped<ContactRepository>();
builder.Services.AddScoped<ContactService>();
builder.Services.AddScoped<NotificationRepository>();
builder.Services.AddScoped<NotificationService>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
        .AllowAnyMethod()
        .AllowAnyHeader();
    });
});

// Bu satır claim mapping’i kapatır
//JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();

//JWT Authentication
//builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
//    .AddJwtBearer(options =>
//    {
//        options.Authority = "https://av6g2opqr.accounts.ondemand.com";
//options.RequireHttpsMetadata = true;

// options.Audience = ... KULLANMA

//options.TokenValidationParameters = new TokenValidationParameters
//{
//    ValidateIssuer = true,
//    ValidIssuer = "https://av6g2opqr.accounts.ondemand.com",

//    ValidateAudience = true,
//    ValidAudience = "477bfd8d-96c2-45df-8ea0-bcd375617229", // token’daki aud

//    ValidateLifetime = true,
//    ValidateIssuerSigningKey = true,
//    NameClaimType = "given_name",
//};

// Debug log
//options.Events = new JwtBearerEvents
//{
//    OnAuthenticationFailed = context =>
//    {
//        Console.WriteLine("JWT validation failed: " + context.Exception.Message);
//        return Task.CompletedTask;
//    }
//};
//    });

string Username = "EKAYA1";
string Password = "Socar.2025!!";
var byteArray = System.Text.Encoding.ASCII.GetBytes($"{Username}:{Password}");
var authHeader = Convert.ToBase64String(byteArray);

builder.Services.AddHttpClient("SapOData", client =>
{
    client.BaseAddress = new Uri("https://svd232ccp0101.socar.local/sap/opu/odata/sap/");
    client.DefaultRequestHeaders.Add("Accept", "application /json");
    client.DefaultRequestHeaders.Add("Authorization", $"Basic {authHeader}");
})
    .ConfigurePrimaryHttpMessageHandler(() =>
    {
        return new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
        };
    });

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
//builder.Services.AddSwaggerGen();

builder.Services.AddAutoMapper(typeof(MappingContact));
builder.Services.AddAutoMapper(typeof(MappingNotification));


// Swagger configuration
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "SapMiddleware", Version = "v1" });

    // Bearer token için Security Definition ekliyoruz
    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Authorization header using the Bearer scheme. Example: 'Bearer {token}'"
    });

    // Security Requirement ekleyerek tüm endpointler için token sorulmasını sağlayabiliriz
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "Bearer"
                }
            },
            Array.Empty<string>()
        }
    });
});


var app = builder.Build();

app.UseCors("AllowAll");

// Configure the HTTP request pipeline.
//if (app.Environment.IsDevelopment())
//{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "SapMiddleware API");
        c.RoutePrefix = "swagger";
    });
//}

app.UseHttpsRedirection();

//app.UseAuthentication();
//app.UseAuthorization();




app.MapControllers();

app.Run();
