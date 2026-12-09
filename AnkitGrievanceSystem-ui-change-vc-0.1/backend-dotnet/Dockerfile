FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

COPY Directory.Build.props Grievance.sln ./
COPY Grievance.Domain/Grievance.Domain.csproj Grievance.Domain/
COPY Grievance.Application/Grievance.Application.csproj Grievance.Application/
COPY Grievance.Persistence/Grievance.Persistence.csproj Grievance.Persistence/
COPY Grievance.Infrastructure/Grievance.Infrastructure.csproj Grievance.Infrastructure/
COPY Grievance.Api/Grievance.Api.csproj Grievance.Api/
COPY Grievance.ApiTests/Grievance.ApiTests.csproj Grievance.ApiTests/
RUN dotnet restore Grievance.sln

COPY . .
RUN dotnet publish Grievance.Api/Grievance.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENV NODE_ENV=production \
    HOST=0.0.0.0 \
    PORT=4000 \
    DATABASE_PATH=/data/grievance.sqlite \
    STORAGE_PATH=/storage \
    COOKIE_SECURE=true \
    CACHE_ENABLED=true \
    REDIS_CONNECTION=redis:6379,abortConnect=false \
    REDIS_INSTANCE_NAME=grievance:
EXPOSE 4000
VOLUME ["/data", "/storage"]
ENTRYPOINT ["dotnet", "Grievance.Api.dll"]
