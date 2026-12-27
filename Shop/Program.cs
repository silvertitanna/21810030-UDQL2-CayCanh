using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Data.SqlClient;

var builder=WebApplication.CreateBuilder(args);
builder.Services.AddAuthentication("session").AddCookie("session",o=>{
    o.Cookie.Name="LaShop";
    o.Cookie.SameSite=SameSiteMode.Strict;
    o.ExpireTimeSpan=TimeSpan.FromHours(2);
    o.Events.OnRedirectToLogin=c=>{c.Response.StatusCode=401;return Task.CompletedTask;};
});
builder.Services.AddAuthorization();
var app=builder.Build();
Store.Init();
app.UseAuthentication();
app.UseAuthorization();
app.MapPost("/login",async (Credentials input,HttpContext ctx)=>{
    if(input.User is not ("admin" or "staff") || string.IsNullOrEmpty(input.Password) ||
       input.Password!=Environment.GetEnvironmentVariable("LA_"+input.User.ToUpperInvariant()))
        return Results.Unauthorized();
    var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.Name,input.User)},"session");
    await ctx.SignInAsync("session",new ClaimsPrincipal(identity));
    return Results.Ok();
});
app.MapPost("/shop",(Request request,HttpContext ctx)=>{
    try{return Results.Ok(Store.Run(request,ctx.User.Identity.Name=="admin")) as IResult;}
    catch(UnauthorizedAccessException){return Results.StatusCode(403);}
    catch(SqlException){return Results.BadRequest("Kiểm tra dữ liệu trùng hoặc đang được sử dụng.");}
    catch(Exception ex) when(ex is ArgumentException or InvalidOperationException){return Results.BadRequest(ex.Message);}
}).RequireAuthorization();
app.Run("http://127.0.0.1:5189");
record Credentials(string User,string Password);
