using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.OpenApi.Models;
using MiddleEarthAPI.Data;
using MiddleEarthAPI.Resources.Extensions;
using System;
using System.IO;
using System.Reflection;

namespace MiddleEarthAPI
{
    public class Startup
    {
        private readonly IWebHostEnvironment _environment;

        public Startup(IWebHostEnvironment environment)
        {
            _environment = environment;
        }

        public void ConfigureServices(IServiceCollection services)
        {
            SwaggerDocumentInfoSetup(services);
            var recordsPath = Path.Combine(_environment.ContentRootPath, "Data", "Records");
            services.AddSingleton(JsonCatalog.Load(recordsPath));

            services.AddControllers()
                .AddJsonOptions(options =>
                {
                    options.JsonSerializerOptions.DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull;
                    options.JsonSerializerOptions.Converters.Add(new DateConverter());
                });
        }

        public void Configure(IApplicationBuilder application)
        {
            SwaggerSetup(application);

            if (_environment.IsDevelopment())
            {
                application.UseDeveloperExceptionPage();
            }

            application.UseHttpsRedirection();

            application.UseRouting();

            application.UseAuthorization();

            application.UseEndpoints(endpoints =>
            {
                endpoints.MapControllers();
            });
        }

        private static void SwaggerDocumentInfoSetup(IServiceCollection services)
        {
            services.AddSwaggerGen(p =>
            {
                p.SwaggerDoc("v1", new OpenApiInfo
                {
                    Title = "MiddleEarthAPI",
                    Version = "v1",
                    Description = "The Middle Earth delivered to you as an API.",
                    Contact = new OpenApiContact
                    {
                        Email = "pmortari@gmail.com",
                        Name = "Phillip Mortari",
                        Url = new Uri("https://github.com/pmortari", UriKind.Absolute)
                    },
                    License = new OpenApiLicense
                    {
                        Name = "GNU General Public License v3.0",
                        Url = new Uri("https://www.gnu.org/licenses/gpl-3.0.html", UriKind.Absolute)
                    }
                });

                var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
                var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
                p.IncludeXmlComments(xmlPath);

                p.CustomSchemaIds(x => x.FullName);
            });
        }

        private static void SwaggerSetup(IApplicationBuilder application)
        {
            application.UseSwagger();
            application.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "MiddleEarthAPI v1"));
        }
    }
}
