# API de la peluquería. Se construye desde la carpeta principal del repositorio.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["Peluqueria web.Api/Peluqueria web.Api.csproj", "Peluqueria web.Api/"]
RUN dotnet restore "Peluqueria web.Api/Peluqueria web.Api.csproj"
COPY ["Peluqueria web.Api/", "Peluqueria web.Api/"]
RUN dotnet publish "Peluqueria web.Api/Peluqueria web.Api.csproj" -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
# Render manda el tráfico al puerto 10000. Hora de Argentina para los turnos.
ENV ASPNETCORE_HTTP_PORTS=10000 \
    TZ=America/Argentina/Buenos_Aires
EXPOSE 10000
ENTRYPOINT ["dotnet", "Peluqueria web.Api.dll"]
