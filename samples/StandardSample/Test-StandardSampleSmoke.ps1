param(
    [string]$WebPath = (Join-Path $PSScriptRoot 'src\StandardSample.Web'),
    [int]$Port = 60724,
    [string]$UserName = 'admin',
    [string]$Password = '1q2w3E*',
    [string]$EnvironmentName,
    [string]$IisExpressPath = 'C:\Program Files (x86)\IIS Express\iisexpress.exe'
)

$ErrorActionPreference = 'Stop'

function Assert-Condition {
    param([bool]$Condition, [string]$Message)
    if (-not $Condition) {
        throw $Message
    }
}

function Get-ResponseText {
    param($Response)
    if ($null -eq $Response) { return '' }
    if ($Response.Content -is [byte[]]) {
        return [System.Text.Encoding]::UTF8.GetString($Response.Content)
    }
    return [string]$Response.Content
}

function Invoke-SmokeRequest {
    param(
        [string]$Uri,
        [Microsoft.PowerShell.Commands.WebRequestSession]$Session,
        [string]$Method = 'GET',
        [hashtable]$Body,
        [hashtable]$Headers,
        [int]$MaximumRedirection = 5
    )

    $parameters = @{
        Uri = $Uri
        Method = $Method
        SkipHttpErrorCheck = $true
        TimeoutSec = 30
        MaximumRedirection = $MaximumRedirection
    }
    if ($Session) { $parameters.WebSession = $Session }
    if ($Body) { $parameters.Body = $Body }
    if ($Headers) { $parameters.Headers = $Headers }
    return Invoke-WebRequest @parameters
}

function Get-AntiForgeryToken {
    param([string]$Html, [string]$Description)
    $match = [regex]::Match($Html, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
    Assert-Condition $match.Success "$Description did not return an anti-forgery token."
    return $match.Groups[1].Value
}

Assert-Condition (Test-Path -LiteralPath $WebPath) "Web project was not found: $WebPath"
Assert-Condition (Test-Path -LiteralPath $IisExpressPath) "IIS Express was not found: $IisExpressPath"

$webRoot = (Resolve-Path -LiteralPath $WebPath).Path
$arguments = "/path:`"$webRoot`" /port:$Port /clr:v4.0 /systray:false"

$previousEnvironment = $env:ASPNETCORE_ENVIRONMENT
$previousDotnetEnvironment = $env:DOTNET_ENVIRONMENT
if (-not [string]::IsNullOrWhiteSpace($EnvironmentName)) {
    $env:ASPNETCORE_ENVIRONMENT = $EnvironmentName
    $env:DOTNET_ENVIRONMENT = $EnvironmentName
}

$process = $null
try {
    $process = Start-Process -FilePath $IisExpressPath -ArgumentList $arguments -PassThru -WindowStyle Hidden
    $baseUrl = "http://localhost:$Port"
    $ready = $false
    for ($attempt = 0; $attempt -lt 180; $attempt++) {
        if ($process.HasExited) {
            throw "StandardSample IIS Express exited before becoming ready (exit code $($process.ExitCode))."
        }
        try {
            $probe = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login"
            if ($probe.StatusCode -eq 200) {
                $ready = $true
                break
            }
        } catch {
        }
        Start-Sleep -Milliseconds 500
    }
    Assert-Condition $ready "StandardSample did not become ready on $baseUrl."

    $loginPage = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login"
    $loginHtml = Get-ResponseText $loginPage
    Assert-Condition ($loginPage.StatusCode -eq 200) "Login page returned $($loginPage.StatusCode)."
    Assert-Condition (-not [string]::IsNullOrWhiteSpace([string]$loginPage.Headers['X-Correlation-Id'])) "Missing X-Correlation-Id header."
    Assert-Condition ($loginHtml -match 'StandardSample') "Login page does not contain StandardSample branding."
    Assert-Condition ($loginHtml -match 'abp-account-layout') "Login page does not use the Basic account layout."
    Assert-Condition ($loginHtml -notmatch 'Could not find the bundle file') "Login page contains a missing bundle-file error."

    $anonymousHandler = [System.Net.Http.HttpClientHandler]::new()
    $anonymousHandler.AllowAutoRedirect = $false
    $anonymousClient = [System.Net.Http.HttpClient]::new($anonymousHandler)
    try {
        $anonymousResponse = $anonymousClient.GetAsync("$baseUrl/Books").GetAwaiter().GetResult()
        $anonymousStatus = [int]$anonymousResponse.StatusCode
        $anonymousResponse.Dispose()
    } finally {
        $anonymousClient.Dispose()
        $anonymousHandler.Dispose()
    }
    Assert-Condition ($anonymousStatus -eq 302) "Anonymous /Books returned $anonymousStatus instead of a login redirect."

    $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
    $loginGet = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login" -Session $session
    $loginGetHtml = Get-ResponseText $loginGet
    $token = Get-AntiForgeryToken -Html $loginGetHtml -Description 'Login GET'

    $loginPost = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login" -Session $session -Method 'POST' -Body @{
        UserName = $UserName
        Password = $Password
        RememberMe = 'false'
        __RequestVerificationToken = $token
    }
    Assert-Condition ((Get-ResponseText $loginPost) -notmatch 'Invalid user name or password') "Login failed."

    $config = Invoke-SmokeRequest -Uri "$baseUrl/Abp/ApplicationConfigurationScript" -Session $session
    $configText = Get-ResponseText $config
    Assert-Condition ($config.StatusCode -eq 200) "Application configuration script returned $($config.StatusCode)."
    Assert-Condition ($configText -match '"isAuthenticated":true') "Application configuration script does not reflect the authenticated session."
    Assert-Condition ($configText -match 'StandardSample\.Books') "Application configuration script does not expose the StandardSample.Books permission."
    Assert-Condition ($configText -match 'StandardSample') "Application configuration script does not include the StandardSample localization resource."

    $homePage = Invoke-SmokeRequest -Uri "$baseUrl/" -Session $session
    $homeHtml = Get-ResponseText $homePage
    Assert-Condition ($homePage.StatusCode -eq 200) "Home returned $($homePage.StatusCode)."
    Assert-Condition ($homeHtml -match 'StandardSample') "Home does not contain StandardSample branding."
    Assert-Condition ($homeHtml -match 'Getting Started') "Home does not render the standard Getting Started page."
    Assert-Condition ($homeHtml -match 'Book Store') "Home does not render the Book Store menu group."
    Assert-Condition ($homeHtml -match 'href="/Books"') "Home does not render the Books menu link."
    Assert-Condition ($homeHtml -match 'href="/Authors"') "Home does not render the Authors menu link."
    Assert-Condition ($homeHtml -match 'abp-application-layout') "Home does not use the Basic application layout."
    Assert-Condition ($homeHtml -notmatch 'Could not find the bundle file') "Home contains a missing bundle-file error."

    $settings = Invoke-SmokeRequest -Uri "$baseUrl/Settings" -Session $session
    $settingsHtml = Get-ResponseText $settings
    Assert-Condition ($settings.StatusCode -eq 200) "/Settings returned $($settings.StatusCode)."
    Assert-Condition ($settingsHtml -match 'FeatureManagementSettings') "/Settings does not render the feature management section."
    Assert-Condition ($settingsHtml -match 'ManageHostFeatures') "/Settings does not render the host features button."
    Assert-Condition ($settingsHtml -match 'Views/FeatureManagement/FeatureManagementSettings\.cshtml\.js') "/Settings does not load its feature management script."

    $featureModal = Invoke-SmokeRequest -Uri "$baseUrl/FeatureManagement/FeatureManagementModal?providerName=T" -Session $session
    $featureModalHtml = Get-ResponseText $featureModal
    Assert-Condition ($featureModal.StatusCode -eq 200) "/FeatureManagement/FeatureManagementModal returned $($featureModal.StatusCode)."
    Assert-Condition ($featureModalHtml -match 'FeatureManagementForm') "Feature management modal does not render its form."
    Assert-Condition ($featureModalHtml -match 'ProviderName') "Feature management modal does not render the provider fields."

    $serviceProxy = Invoke-SmokeRequest -Uri "$baseUrl/Abp/ServiceProxyScript" -Session $session
    Assert-Condition ($serviceProxy.StatusCode -eq 200) "/Abp/ServiceProxyScript returned $($serviceProxy.StatusCode)."
    Assert-Condition ((Get-ResponseText $serviceProxy) -match 'abp\.services\.app\.feature') "Service proxy script does not include the feature application service."

    $tenants = Invoke-SmokeRequest -Uri "$baseUrl/Tenants" -Session $session
    $tenantsHtml = Get-ResponseText $tenants
    Assert-Condition ($tenants.StatusCode -eq 200) "/Tenants returned $($tenants.StatusCode)."
    Assert-Condition ($tenantsHtml -match 'TenantsTable') "/Tenants does not render the tenants table."
    Assert-Condition ($tenantsHtml -match 'Views/Tenants/Index\.cshtml\.js') "/Tenants does not load its page script."
    Assert-Condition ($tenantsHtml -notmatch 'connection-string-modal-url') "/Tenants still renders the non-modern connection strings action."

    $books = Invoke-SmokeRequest -Uri "$baseUrl/Books" -Session $session
    $booksHtml = Get-ResponseText $books
    Assert-Condition ($books.StatusCode -eq 200) "/Books returned $($books.StatusCode)."
    Assert-Condition ($booksHtml -match 'BooksTable') "/Books does not render the books table."
    Assert-Condition ($booksHtml -match 'ExportBooksToExcelButton') "/Books does not render the Excel export action."
    Assert-Condition ($booksHtml -match 'NewBookButton') "/Books does not render the New Book action."
    Assert-Condition ($booksHtml -match 'Views/Books/Index\.cshtml\.js') "/Books does not load its page script."

    $authors = Invoke-SmokeRequest -Uri "$baseUrl/Authors" -Session $session
    Assert-Condition ($authors.StatusCode -eq 200) "/Authors returned $($authors.StatusCode)."
    Assert-Condition ((Get-ResponseText $authors) -match 'AuthorsTable') "/Authors does not render the authors table."

    $localizedBooks = Invoke-SmokeRequest -Uri "$baseUrl/en/Books" -Session $session
    $localizedBooksHtml = Get-ResponseText $localizedBooks
    Assert-Condition ($localizedBooks.StatusCode -eq 200) "/en/Books returned $($localizedBooks.StatusCode)."
    Assert-Condition ($localizedBooksHtml -match 'Views/Books/Index\.cshtml\.js') "/en/Books does not render the localized books page."

    $api = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book" -Session $session
    $apiText = Get-ResponseText $api
    Assert-Condition ($api.StatusCode -eq 200) "/api/app/book returned $($api.StatusCode)."
    Assert-Condition ($apiText -match '"items"') "/api/app/book did not return the list envelope."
    Assert-Condition ($apiText -match '1984') "/api/app/book did not return the standard seeded book 1984."

    $authorApi = Invoke-SmokeRequest -Uri "$baseUrl/api/app/author" -Session $session
    $authorText = Get-ResponseText $authorApi
    Assert-Condition ($authorApi.StatusCode -eq 200) "/api/app/author returned $($authorApi.StatusCode)."
    Assert-Condition ($authorText -match 'George Orwell') "/api/app/author did not return the standard seeded author George Orwell."

    $authorLookup = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book/author-lookup" -Session $session
    Assert-Condition ($authorLookup.StatusCode -eq 200) "/api/app/book/author-lookup returned $($authorLookup.StatusCode)."
    Assert-Condition ((Get-ResponseText $authorLookup) -match 'George Orwell') "/api/app/book/author-lookup did not return the seeded author."

    $authorCreateModal = Invoke-SmokeRequest -Uri "$baseUrl/Authors/CreateModal" -Session $session
    $authorCreateModalHtml = Get-ResponseText $authorCreateModal
    Assert-Condition ($authorCreateModal.StatusCode -eq 200) "/Authors/CreateModal returned $($authorCreateModal.StatusCode)."
    Assert-Condition ($authorCreateModalHtml -match 'CreateAuthorForm') "/Authors/CreateModal does not render the create modal form."
    $authorCreateToken = Get-AntiForgeryToken -Html $authorCreateModalHtml -Description 'Author create modal'

    $newAuthorName = "Standard Author " + [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $createAuthor = Invoke-SmokeRequest -Uri "$baseUrl/Authors/CreateModal" -Session $session -Method 'POST' -Body @{
        Name = $newAuthorName
        BirthDate = '1970-01-02'
        ShortBio = 'Created by the StandardSample smoke test.'
        __RequestVerificationToken = $authorCreateToken
    }
    Assert-Condition ($createAuthor.StatusCode -eq 204) "/Authors/CreateModal POST returned $($createAuthor.StatusCode)."

    $authorsAfterCreate = Invoke-SmokeRequest -Uri "$baseUrl/api/app/author?MaxResultCount=1000" -Session $session
    $authorsAfterCreateText = Get-ResponseText $authorsAfterCreate
    Assert-Condition ($authorsAfterCreateText -match [regex]::Escape($newAuthorName)) "Created author was not returned by the API."
    $createdAuthor = ($authorsAfterCreateText | ConvertFrom-Json).items | Where-Object { $_.name -eq $newAuthorName } | Select-Object -First 1
    Assert-Condition ($null -ne $createdAuthor) "Could not find the created author in the API response."
    $createdAuthorId = [string]$createdAuthor.id

    $authorEditModal = Invoke-SmokeRequest -Uri "$baseUrl/Authors/EditModal/$createdAuthorId" -Session $session
    $authorEditModalHtml = Get-ResponseText $authorEditModal
    Assert-Condition ($authorEditModal.StatusCode -eq 200) "/Authors/EditModal returned $($authorEditModal.StatusCode)."
    Assert-Condition ($authorEditModalHtml -match 'EditAuthorForm') "/Authors/EditModal does not render the edit modal form."
    Assert-Condition ($authorEditModalHtml -match [regex]::Escape($newAuthorName)) "/Authors/EditModal does not contain the author name."
    $authorEditToken = Get-AntiForgeryToken -Html $authorEditModalHtml -Description 'Author edit modal'
    $editedAuthorName = $newAuthorName + " Edited"
    $editAuthor = Invoke-SmokeRequest -Uri "$baseUrl/Authors/EditModal/$createdAuthorId" -Session $session -Method 'POST' -Body @{
        Name = $editedAuthorName
        BirthDate = '1971-02-03'
        ShortBio = 'Updated by the StandardSample smoke test.'
        ConcurrencyStamp = [string]$createdAuthor.concurrencyStamp
        __RequestVerificationToken = $authorEditToken
    }
    Assert-Condition ($editAuthor.StatusCode -eq 204) "/Authors/EditModal POST returned $($editAuthor.StatusCode)."

    $authorAfterEdit = Invoke-SmokeRequest -Uri "$baseUrl/api/app/author/$createdAuthorId" -Session $session
    Assert-Condition ((Get-ResponseText $authorAfterEdit) -match [regex]::Escape($editedAuthorName)) "Edited author was not returned by the API."

    $createModal = Invoke-SmokeRequest -Uri "$baseUrl/Books/CreateModal" -Session $session
    $createModalHtml = Get-ResponseText $createModal
    Assert-Condition ($createModal.StatusCode -eq 200) "/Books/CreateModal returned $($createModal.StatusCode)."
    Assert-Condition ($createModalHtml -match 'CreateBookForm') "/Books/CreateModal does not render the create modal form."
    $createToken = Get-AntiForgeryToken -Html $createModalHtml -Description 'Book create modal'

    $newBookName = "Standard Sample Smoke " + [Guid]::NewGuid().ToString('N').Substring(0, 8)
    $create = Invoke-SmokeRequest -Uri "$baseUrl/Books/CreateModal" -Session $session -Method 'POST' -Body @{
        Name = $newBookName
        AuthorId = $createdAuthorId
        Type = '4'
        PublishDate = '2026-01-02'
        Price = '12.5'
        __RequestVerificationToken = $createToken
    }
    Assert-Condition ($create.StatusCode -eq 204) "/Books/CreateModal POST returned $($create.StatusCode)."

    $booksAfterCreate = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book?MaxResultCount=1000" -Session $session
    $booksAfterCreateText = Get-ResponseText $booksAfterCreate
    Assert-Condition ($booksAfterCreateText -match [regex]::Escape($newBookName)) "Created book was not returned by the API."
    Assert-Condition ($booksAfterCreateText -match [regex]::Escape($editedAuthorName)) "Created book API response does not include the author name."
    $createdBook = ($booksAfterCreateText | ConvertFrom-Json).items | Where-Object { $_.name -eq $newBookName } | Select-Object -First 1
    Assert-Condition ($null -ne $createdBook) "Could not find the created book in the API response."
    $createdBookId = [string]$createdBook.id

    $bookEditModal = Invoke-SmokeRequest -Uri "$baseUrl/Books/EditModal/$createdBookId" -Session $session
    $bookEditModalHtml = Get-ResponseText $bookEditModal
    Assert-Condition ($bookEditModal.StatusCode -eq 200) "/Books/EditModal returned $($bookEditModal.StatusCode)."
    Assert-Condition ($bookEditModalHtml -match 'EditBookForm') "/Books/EditModal does not render the edit modal form."
    $bookEditToken = Get-AntiForgeryToken -Html $bookEditModalHtml -Description 'Book edit modal'
    $editedBookName = $newBookName + " Edited"
    $editBook = Invoke-SmokeRequest -Uri "$baseUrl/Books/EditModal/$createdBookId" -Session $session -Method 'POST' -Body @{
        Name = $editedBookName
        AuthorId = $createdAuthorId
        Type = '5'
        PublishDate = '2026-01-03'
        Price = '13.5'
        ConcurrencyStamp = [string]$createdBook.concurrencyStamp
        __RequestVerificationToken = $bookEditToken
    }
    Assert-Condition ($editBook.StatusCode -eq 204) "/Books/EditModal POST returned $($editBook.StatusCode)."

    $bookAfterEdit = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book/$createdBookId" -Session $session
    Assert-Condition ((Get-ResponseText $bookAfterEdit) -match [regex]::Escape($editedBookName)) "Edited book was not returned by the API."

    $bookTokenResponse = Invoke-SmokeRequest -Uri "$baseUrl/api/app/Book/download-token" -Session $session
    $bookTokenText = Get-ResponseText $bookTokenResponse
    Assert-Condition ($bookTokenResponse.StatusCode -eq 200) "/api/app/Book/download-token returned $($bookTokenResponse.StatusCode)."
    $bookToken = ($bookTokenText | ConvertFrom-Json).token
    Assert-Condition (-not [string]::IsNullOrWhiteSpace([string]$bookToken)) "Book download token was empty."
    $bookExcel = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book/as-excel-file?downloadToken=$([uri]::EscapeDataString([string]$bookToken))"
    Assert-Condition ($bookExcel.StatusCode -eq 200) "/api/app/book/as-excel-file returned $($bookExcel.StatusCode)."
    Assert-Condition ([string]$bookExcel.Headers['Content-Type'] -match 'spreadsheetml') "Book Excel response has an unexpected content type."
    Assert-Condition ($bookExcel.RawContentLength -gt 100) "Book Excel response is empty."

    $authorTokenResponse = Invoke-SmokeRequest -Uri "$baseUrl/api/app/Author/download-token" -Session $session
    $authorTokenText = Get-ResponseText $authorTokenResponse
    Assert-Condition ($authorTokenResponse.StatusCode -eq 200) "/api/app/Author/download-token returned $($authorTokenResponse.StatusCode)."
    $authorToken = ($authorTokenText | ConvertFrom-Json).token
    Assert-Condition (-not [string]::IsNullOrWhiteSpace([string]$authorToken)) "Author download token was empty."
    $authorExcel = Invoke-SmokeRequest -Uri "$baseUrl/api/app/author/as-excel-file?downloadToken=$([uri]::EscapeDataString([string]$authorToken))"
    Assert-Condition ($authorExcel.StatusCode -eq 200) "/api/app/author/as-excel-file returned $($authorExcel.StatusCode)."
    Assert-Condition ([string]$authorExcel.Headers['Content-Type'] -match 'spreadsheetml') "Author Excel response has an unexpected content type."
    Assert-Condition ($authorExcel.RawContentLength -gt 100) "Author Excel response is empty."

    $xsrfToken = $session.Cookies.GetCookies([Uri]$baseUrl)['XSRF-TOKEN']
    Assert-Condition ($null -ne $xsrfToken) "Session did not receive an XSRF-TOKEN cookie for API mutations."
    $deleteHeaders = @{ RequestVerificationToken = $xsrfToken.Value }
    $deleteBook = Invoke-SmokeRequest -Uri "$baseUrl/api/app/Book/$createdBookId" -Session $session -Method 'DELETE' -Headers $deleteHeaders
    Assert-Condition ($deleteBook.StatusCode -eq 204 -or $deleteBook.StatusCode -eq 200) "/api/app/Book DELETE returned $($deleteBook.StatusCode)."
    $deleteAuthor = Invoke-SmokeRequest -Uri "$baseUrl/api/app/Author/$createdAuthorId" -Session $session -Method 'DELETE' -Headers $deleteHeaders
    Assert-Condition ($deleteAuthor.StatusCode -eq 204 -or $deleteAuthor.StatusCode -eq 200) "/api/app/Author DELETE returned $($deleteAuthor.StatusCode)."

    $bookAfterDelete = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book?MaxResultCount=1000" -Session $session
    Assert-Condition ((Get-ResponseText $bookAfterDelete) -notmatch [regex]::Escape($editedBookName)) "Deleted book is still returned by the API."
    $authorAfterDelete = Invoke-SmokeRequest -Uri "$baseUrl/api/app/author?MaxResultCount=1000" -Session $session
    Assert-Condition ((Get-ResponseText $authorAfterDelete) -notmatch [regex]::Escape($editedAuthorName)) "Deleted author is still returned by the API."

    $notFound = Invoke-SmokeRequest -Uri "$baseUrl/does-not-exist" -Session $session
    Assert-Condition ($notFound.StatusCode -eq 404) "Missing route returned $($notFound.StatusCode) instead of 404."

    Write-Host "[PASS] StandardSample on $baseUrl"
} finally {
    $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
    $env:DOTNET_ENVIRONMENT = $previousDotnetEnvironment
    if ($process -and -not $process.HasExited) {
        Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
    }
}
