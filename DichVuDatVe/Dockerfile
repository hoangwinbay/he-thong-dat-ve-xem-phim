FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["DichVuDatVe.csproj", "./"]
RUN dotnet restore "DichVuDatVe.csproj"
COPY . .
RUN dotnet publish "DichVuDatVe.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV HTTP_PORT=5086 \
    GRPC_PORT=6086
EXPOSE 5086 6086
ENTRYPOINT ["dotnet", "DichVuDatVe.dll"]
