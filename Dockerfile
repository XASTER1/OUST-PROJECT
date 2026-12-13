# صورة تشغيل الـAPI على أي هوست: .NET 8 + ملف البيانات على فوليوم ثابت.
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY oust-university-system/backend/src/Oust.Api/Oust.Api.csproj oust-university-system/backend/src/Oust.Api/
RUN dotnet restore oust-university-system/backend/src/Oust.Api/Oust.Api.csproj
COPY oust-university-system/backend/src/Oust.Api/ oust-university-system/backend/src/Oust.Api/
RUN dotnet publish oust-university-system/backend/src/Oust.Api/Oust.Api.csproj -c Release -o /out --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
COPY oust-university-system/deploy/entrypoint.sh /app/entrypoint.sh
RUN chmod +x /app/entrypoint.sh && mkdir -p /data
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    Excel__Path=/data/OUST-University-System-DataStore.xlsx \
    Excel__Seed=true \
    Excel__Reseed=false \
    DOTNET_CLI_TELEMETRY_OPTOUT=1
EXPOSE 8080
ENTRYPOINT ["/app/entrypoint.sh"]
