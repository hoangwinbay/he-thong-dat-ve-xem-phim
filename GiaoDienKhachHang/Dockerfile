FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["GiaoDienKhachHang.csproj", "./"]
RUN dotnet restore "GiaoDienKhachHang.csproj"
COPY . .
RUN dotnet publish "GiaoDienKhachHang.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:5254
EXPOSE 5254
ENTRYPOINT ["dotnet", "GiaoDienKhachHang.dll"]
