FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY backend/ ./backend/
RUN dotnet restore backend/src/TroSinhVien.WebApi/TroSinhVien.WebApi.csproj
RUN dotnet publish backend/src/TroSinhVien.WebApi/TroSinhVien.WebApi.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
COPY --from=build /app/publish .
RUN mkdir -p wwwroot/uploads
ENTRYPOINT ["dotnet", "TroSinhVien.WebApi.dll"]
