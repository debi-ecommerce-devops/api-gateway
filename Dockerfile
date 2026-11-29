# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file for layer caching
COPY ["eCommerce.API.Gateway/eCommerce.API.Gateway.csproj", "eCommerce.API.Gateway/"]
RUN dotnet restore "eCommerce.API.Gateway/eCommerce.API.Gateway.csproj"

# Copy source and publish
COPY . .
WORKDIR "/src/eCommerce.API.Gateway"
RUN dotnet publish "eCommerce.API.Gateway.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Runtime Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_HTTP_PORTS=8080

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

USER $APP_UID

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "eCommerce.API.Gateway.dll"]
