FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore against only the project files first for better layer caching.
COPY src/Shared.SeedData/Shared.SeedData.csproj Shared.SeedData/
COPY src/MockWorkdayApi/MockWorkdayApi.csproj MockWorkdayApi/
RUN dotnet restore MockWorkdayApi/MockWorkdayApi.csproj

# Copy the full source for the referenced projects and publish.
COPY src/Shared.SeedData/ Shared.SeedData/
COPY src/MockWorkdayApi/ MockWorkdayApi/
RUN dotnet publish MockWorkdayApi/MockWorkdayApi.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "MockWorkdayApi.dll"]
