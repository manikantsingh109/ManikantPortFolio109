# Build from the folder containing ManikantPortFolio.csproj
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ManikantPortFolio.csproj", "./"]
RUN dotnet restore "ManikantPortFolio.csproj"
COPY . .
RUN dotnet publish "ManikantPortFolio.csproj" -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /out/ ./
USER app
ENTRYPOINT ["dotnet", "ManikantPortFolio.dll"]
