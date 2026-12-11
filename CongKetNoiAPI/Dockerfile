FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["CongKetNoiAPI.csproj", "./"]
RUN dotnet restore "CongKetNoiAPI.csproj"
COPY . .
RUN dotnet publish "CongKetNoiAPI.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:5005
EXPOSE 5005
ENTRYPOINT ["dotnet", "CongKetNoiAPI.dll"]
