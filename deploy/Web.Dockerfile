# Página web de la peluquería (Blazor). Se construye desde la carpeta principal del repositorio.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Se copia todo el código ANTES de restaurar: .NET 10 decide qué archivos de Blazor
# (_framework/blazor.web.js) incluir mirando los componentes del proyecto.
COPY ["Peluqueria web.Shared/", "Peluqueria web.Shared/"]
COPY ["Peluqueria web.Web/", "Peluqueria web.Web/"]
RUN dotnet publish "Peluqueria web.Web/Peluqueria web.Web.csproj" -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=10000 \
    TZ=America/Argentina/Buenos_Aires
EXPOSE 10000
ENTRYPOINT ["dotnet", "Peluqueria web.Web.dll"]
