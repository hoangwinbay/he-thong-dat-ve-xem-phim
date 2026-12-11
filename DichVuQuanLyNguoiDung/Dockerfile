FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DichVuQuanLyNguoiDung.csproj", "./"]
RUN dotnet restore "DichVuQuanLyNguoiDung.csproj"
COPY . .
RUN dotnet publish "DichVuQuanLyNguoiDung.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV HTTP_PORT=5244 \
    GRPC_PORT=6244
EXPOSE 5244 6244
ENTRYPOINT ["dotnet", "DichVuQuanLyNguoiDung.dll"]
