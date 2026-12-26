FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY backend/Salto.Api/Salto.Api.csproj backend/Salto.Api/
COPY backend/Salto.Worker/Salto.Worker.csproj backend/Salto.Worker/
RUN dotnet restore backend/Salto.Api/Salto.Api.csproj \
    && dotnet restore backend/Salto.Worker/Salto.Worker.csproj

COPY backend/ backend/
RUN dotnet publish backend/Salto.Api/Salto.Api.csproj -c Release -o /app/api /p:UseAppHost=false
RUN dotnet publish backend/Salto.Worker/Salto.Worker.csproj -c Release -o /app/worker /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS api
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/api .
ENTRYPOINT ["dotnet", "Salto.Api.dll"]

FROM mcr.microsoft.com/dotnet/runtime:9.0 AS worker
WORKDIR /app
COPY --from=build /app/worker .
ENTRYPOINT ["dotnet", "Salto.Worker.dll"]
