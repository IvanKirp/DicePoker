FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["DicePoker.Server/DicePoker.Server.csproj", "DicePoker.Server/"]
COPY ["DicePoker/DicePoker.csproj", "DicePoker/"]
COPY ["DicePoker.Shared/DicePoker.Shared.csproj", "DicePoker.Shared/"]
RUN dotnet restore "DicePoker.Server/DicePoker.Server.csproj"

COPY . .
RUN dotnet publish "DicePoker.Server/DicePoker.Server.csproj" \
	--configuration Release \
	--output /app/publish \
	--no-restore \
	/p:UseAppHost=false

RUN framework_script=$(find /app/publish/wwwroot/_framework -maxdepth 1 -type f -name 'blazor.webassembly.*.js' | head -n 1) \
	&& test -n "$framework_script" \
	&& framework_name=$(basename "$framework_script") \
	&& sed -i "s|_framework/blazor.webassembly#\[.{fingerprint}\].js|_framework/$framework_name|" /app/publish/wwwroot/index.html

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "DicePoker.Server.dll"]
