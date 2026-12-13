# صورة تشغيل الـAPI على أي هوست: .NET 8 + ملف البيانات على فوليوم ثابت.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY backend/src/Oust.Api/Oust.Api.csproj backend/src/Oust.Api/
RUN dotnet restore backend/src/Oust.Api/Oust.Api.csproj
COPY backend/src/Oust.Api/ backend/src/Oust.Api/
RUN dotnet publish backend/src/Oust.Api/Oust.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
COPY deploy/entrypoint.sh /app/entrypoint.sh
RUN chmod +x /app/entrypoint.sh && mkdir -p /data
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Excel__Path=/data/OUST-University-System-DataStore.xlsx \
    Excel__Seed=true \
    Excel__Reseed=false \
    DOTNET_CLI_TELEMETRY_OPTOUT=1
EXPOSE 8080
ENTRYPOINT ["/app/entrypoint.sh"]
