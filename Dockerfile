FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Kt3Demo.Api/Kt3Demo.Api.csproj src/Kt3Demo.Api/
RUN dotnet restore src/Kt3Demo.Api/Kt3Demo.Api.csproj

COPY src/Kt3Demo.Api/ src/Kt3Demo.Api/
RUN dotnet publish src/Kt3Demo.Api/Kt3Demo.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

ENTRYPOINT ["dotnet", "Kt3Demo.Api.dll"]
