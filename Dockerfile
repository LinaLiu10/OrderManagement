FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY OrderManagement.Domain/*.csproj OrderManagement.Domain/
COPY OrderManagement.Application/*.csproj OrderManagement.Application/
COPY OrderManagement.Infrastructure/*.csproj OrderManagement.Infrastructure/
COPY OrderManagement.Web/*.csproj OrderManagement.Web/
RUN dotnet restore OrderManagement.Web/OrderManagement.Web.csproj -p:Configuration=Release

COPY . .
RUN dotnet publish OrderManagement.Web/OrderManagement.Web.csproj -c Release --no-restore -o /out \
    -p:UseAppHost=false -p:DebugType=None

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out/ ./
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "OrderManagement.Web.dll"]
