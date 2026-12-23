# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Сначала восстанавливаем зависимости (слой кэшируется, пока не изменились csproj).
COPY LetovoSchedule/LetovoSchedule.csproj LetovoSchedule/
RUN dotnet restore LetovoSchedule/LetovoSchedule.csproj

COPY LetovoSchedule/ LetovoSchedule/
RUN dotnet publish LetovoSchedule/LetovoSchedule.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "LetovoSchedule.dll"]
