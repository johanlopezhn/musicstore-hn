FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/MusicStore.Domain/MusicStore.Domain.csproj", "src/MusicStore.Domain/"]
COPY ["src/MusicStore.Application/MusicStore.Application.csproj", "src/MusicStore.Application/"]
COPY ["src/MusicStore.Infrastructure/MusicStore.Infrastructure.csproj", "src/MusicStore.Infrastructure/"]
COPY ["src/MusicStore.Api/MusicStore.Api.csproj", "src/MusicStore.Api/"]
RUN dotnet restore "src/MusicStore.Api/MusicStore.Api.csproj"

COPY . .
RUN dotnet publish "src/MusicStore.Api/MusicStore.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

USER root
RUN mkdir -p /data && chown -R app:app /data
USER app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MusicStore.Api.dll"]
