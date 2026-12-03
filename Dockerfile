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
	&& dotnet_script=$(find /app/publish/wwwroot/_framework -maxdepth 1 -type f -name 'dotnet.*.js' ! -name 'dotnet.native.*' ! -name 'dotnet.runtime.*' | head -n 1) \
	&& native_script=$(find /app/publish/wwwroot/_framework -maxdepth 1 -type f -name 'dotnet.native.*.js' | head -n 1) \
	&& runtime_script=$(find /app/publish/wwwroot/_framework -maxdepth 1 -type f -name 'dotnet.runtime.*.js' | head -n 1) \
	&& test -n "$dotnet_script" \
	&& test -n "$native_script" \
	&& test -n "$runtime_script" \
	&& dotnet_name=$(basename "$dotnet_script") \
	&& native_name=$(basename "$native_script") \
	&& runtime_name=$(basename "$runtime_script") \
	&& sed -i "s|_framework/blazor.webassembly#\[.{fingerprint}\].js|_framework/$framework_name|" /app/publish/wwwroot/index.html \
	&& importmap="<script type=\"importmap\">{\"imports\":{\"./_framework/dotnet.js\":\"./_framework/$dotnet_name\",\"./_framework/dotnet.native.js\":\"./_framework/$native_name\",\"./_framework/dotnet.runtime.js\":\"./_framework/$runtime_name\"}}</script>" \
	&& sed -i "s|<script type=\"importmap\"></script>|$importmap|" /app/publish/wwwroot/index.html

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_ENVIRONMENT=Production
COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "DicePoker.Server.dll"]
