FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["ElectricityData.sln", "./"]
COPY ["src/ElectricityData.Domain/ElectricityData.Domain.csproj", "src/ElectricityData.Domain/"]
COPY ["src/ElectricityData.Application/ElectricityData.Application.csproj", "src/ElectricityData.Application/"]
COPY ["src/ElectricityData.Infrastructure/ElectricityData.Infrastructure.csproj", "src/ElectricityData.Infrastructure/"]
COPY ["src/ElectricityData.Api/ElectricityData.Api.csproj", "src/ElectricityData.Api/"]
RUN dotnet restore "src/ElectricityData.Api/ElectricityData.Api.csproj"

COPY . .
RUN dotnet publish "src/ElectricityData.Api/ElectricityData.Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN mkdir -p /app/data

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
VOLUME ["/app/data"]

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ElectricityData.Api.dll"]
