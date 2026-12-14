# Página web de la peluquería (Blazor). Se construye desde la carpeta principal del repositorio.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Peluqueria web.Shared/Peluqueria web.Shared.csproj", "Peluqueria web.Shared/"]
COPY ["Peluqueria web.Web/Peluqueria web.Web.csproj", "Peluqueria web.Web/"]
RUN dotnet restore "Peluqueria web.Web/Peluqueria web.Web.csproj"
COPY ["Peluqueria web.Shared/", "Peluqueria web.Shared/"]
COPY ["Peluqueria web.Web/", "Peluqueria web.Web/"]
RUN dotnet publish "Peluqueria web.Web/Peluqueria web.Web.csproj" -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=10000 \
    TZ=America/Argentina/Buenos_Aires
EXPOSE 10000
ENTRYPOINT ["dotnet", "Peluqueria web.Web.dll"]
