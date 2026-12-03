# Etapa de compilación
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar todos los archivos .csproj respetando la estructura de capas
COPY ["src/EMCYA.Domain/EMCYA.Domain.csproj", "src/EMCYA.Domain/"]
COPY ["src/EMCYA.Application/EMCYA.Application.csproj", "src/EMCYA.Application/"]
COPY ["src/EMCYA.Infrastructure/EMCYA.Infrastructure.csproj", "src/EMCYA.Infrastructure/"]
COPY ["src/EMCYA.Modulos.Proyecciones/EMCYA.Modulos.Proyecciones.csproj", "src/EMCYA.Modulos.Proyecciones/"]
COPY ["src/EMCYA.Web/EMCYA.Web.csproj", "src/EMCYA.Web/"]

# Restaurar dependencias del proyecto web ejecutable
RUN dotnet restore "src/EMCYA.Web/EMCYA.Web.csproj"

# Copiar todo el código fuente restante
COPY . .

# Compilar y publicar
WORKDIR "/src/src/EMCYA.Web"
RUN dotnet publish "EMCYA.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa final de ejecución
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Instalar dependencias nativas necesarias para SkiaSharp y PDFium (Docnet.Core)
RUN apt-get update && apt-get install -y \
    libfontconfig1 \
    libfreetype6 \
    libx11-6 \
    libxext6 \
    libxrender1 \
    libgdiplus \
    && rm -rf /var/lib/apt/lists/*

EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "EMCYA.Web.dll"]