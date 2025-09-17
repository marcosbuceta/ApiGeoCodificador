using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Geo.Infrastructure;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using System;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.OpenApi.Models;
using System.Collections.Generic;

namespace Geo.Api
{
    public class Startup
    {
        // Patron IOptions
        public IConfiguration Configuration { get; }
        public Startup(IConfiguration cfg) => Configuration = cfg;

        public void ConfigureServices(IServiceCollection services)
        {
            services.AddControllers();

            // Autenticación con JWT
            services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = "https://tu-auth-server"; // URL del Authorization Server
                    options.Audience = "geoapi"; // debe coincidir con el recurso definido en tu IdP
                    options.RequireHttpsMetadata = false; // true en producción con HTTPS
                });

            // Swagger con soporte OAuth2
            services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Geo API", Version = "v1" });

                c.AddSecurityDefinition("oauth2", new OpenApiSecurityScheme
                {
                    Type = SecuritySchemeType.OAuth2,
                    Flows = new OpenApiOAuthFlows
                    {
                        AuthorizationCode = new OpenApiOAuthFlow
                        {
                            AuthorizationUrl = new Uri("https://tu-auth-server/connect/authorize"),
                            TokenUrl = new Uri("https://tu-auth-server/connect/token"),
                            Scopes = new Dictionary<string, string>
                    {
                        { "geoapi", "Acceso a la API Geo" }
                    }
                        }
                    }
                });

                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                    {
                        {
                            new OpenApiSecurityScheme
                            {
                                Reference = new OpenApiReference
                                {
                                    Type = ReferenceType.SecurityScheme,
                                    Id = "oauth2"
                                }
                            },
                            new[] { "geoapi" }
                        }
                    });
            });


            services.AddDbContext<AppDbContext>(opts =>
                opts.UseSqlServer(Configuration.GetConnectionString("Sql")));

            // Rabbit
            services.AddSingleton<IConnectionFactory>(sp => new ConnectionFactory
            {
                HostName = Configuration["Rabbit:Host"],
                UserName = Configuration["Rabbit:User"],
                Password = Configuration["Rabbit:Pass"],
                DispatchConsumersAsync = true
            });

            services.AddSingleton(sp =>
            {
                var factory = sp.GetRequiredService<IConnectionFactory>();
                return factory.CreateConnection();
            });

            services.AddSingleton(sp =>
            {
                var conn = sp.GetRequiredService<RabbitMQ.Client.IConnection>();
                var ch = conn.CreateModel();
                var exchange = Configuration["Rabbit:Exchange"];
                ch.ExchangeDeclare(exchange, ExchangeType.Topic, durable: true);
                ch.QueueDeclare(Configuration["Rabbit:RequestQueue"], durable: true, exclusive: false, autoDelete: false);
                ch.QueueBind(Configuration["Rabbit:RequestQueue"], exchange, Configuration["Rabbit:RequestRoutingKey"]);
                ch.QueueDeclare(Configuration["Rabbit:ResultQueue"], durable: true, exclusive: false, autoDelete: false);
                ch.QueueBind(Configuration["Rabbit:ResultQueue"], exchange, Configuration["Rabbit:ResultRoutingKey"]);
                return ch;
            });

            // background service to consume results and update DB
            services.AddHostedService<Services.ResultConsumerService>();

            services.AddSwaggerGen();
        }

        public void Configure(IApplicationBuilder app, IHostEnvironment env, AppDbContext db)
        {
            // ensure db created
            db.Database.EnsureCreated();

            if (env.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
                app.UseSwagger();
                app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json","Geo API v1"));
            }

            app.UseRouting();
            app.UseAuthentication();
            app.UseAuthentication();

            app.UseEndpoints(endpoints => endpoints.MapControllers());
        }
    }
}
