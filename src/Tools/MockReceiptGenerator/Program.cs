using MockReceiptGenerator.Contracts;
using MockReceiptGenerator.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReceiptFrontend", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "MockReceiptGenerator",
        Version = "v1"
    });
});
builder.Services.AddScoped<ReceiptParser>();

var app = builder.Build();
app.UseCors("ReceiptFrontend");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "MockReceiptGenerator v1");
    });

    app.UseHttpsRedirection();

    app.MapPost("/api/receipts/preview", (ReceiptPreviewRequest request, ReceiptParser parser) =>
    {
        var data = parser.Parse(request.Text);
        var isValid = parser.HasRequiredData(data);

        var response = new ReceiptPreviewResponse
        {
            IsValid = isValid,
            Message = isValid
                ? "Los datos del comprobante son válidos."
                : "Faltan datos obligatorios en el comprobante.",
            Data = data
        };

        return Results.Ok(response);
    })
    .WithName("PreviewReceipt")
    .WithOpenApi();

    app.Run();
}