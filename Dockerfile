# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Копируем проект целиком: restore должен видеть .razor-файлы, иначе SDK не добавит
# Microsoft.AspNetCore.App.Internal.Assets и в образ не попадут скрипты Blazor (_framework/blazor.web.js).
COPY LetovoSchedule/ LetovoSchedule/
RUN dotnet restore LetovoSchedule/LetovoSchedule.csproj \
    && dotnet publish LetovoSchedule/LetovoSchedule.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
EXPOSE 8080
COPY --from=build /app/publish .
USER app
ENTRYPOINT ["dotnet", "LetovoSchedule.dll"]
