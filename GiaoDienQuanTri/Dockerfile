FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["GiaoDienQuanTri.csproj", "./"]
RUN dotnet restore "GiaoDienQuanTri.csproj"
COPY . .
RUN dotnet publish "GiaoDienQuanTri.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:5074
EXPOSE 5074
ENTRYPOINT ["dotnet", "GiaoDienQuanTri.dll"]
