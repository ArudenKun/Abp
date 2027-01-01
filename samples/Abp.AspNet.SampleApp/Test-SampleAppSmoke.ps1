param(
    [string]$BasicWebPath = (Join-Path $PSScriptRoot 'src\Abp.AspNet.SampleApp.Web'),
    [string]$AdminLteWebPath = (Join-Path $PSScriptRoot 'src\Abp.AspNet.SampleApp.Web.AdminLte'),
    [int]$BasicPort = 60722,
    [int]$AdminLtePort = 60723,
    [string]$UserName = 'admin',
    [string]$Password = '1q2w3E*',
    [string]$EnvironmentName,
    [string]$TestReportEmail,
    [string]$MailpitApiUrl,
    [switch]$SkipBasic,
    [switch]$SkipAdminLte,
    [string]$IisExpressPath = 'C:\Program Files (x86)\IIS Express\iisexpress.exe'
)

$ErrorActionPreference = 'Stop'

function Assert-Condition {
    param(
        [bool]$Condition,
        [string]$Message
    )

    if (-not $Condition) {
        throw $Message
    }
}

function Get-ResponseText {
    param($Response)

    if ($null -eq $Response) {
        return ''
    }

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
        [int]$MaximumRedirection = 5,
        [switch]$NoRedirection
    )

    $parameters = @{
        Uri = $Uri
        Method = $Method
        SkipHttpErrorCheck = $true
        TimeoutSec = 30
        MaximumRedirection = $MaximumRedirection
    }

    if ($Session) {
        $parameters.WebSession = $Session
    }

    if ($Body) {
        $parameters.Body = $Body
    }

    if ($NoRedirection) {
        $parameters.MaximumRedirection = 0
    }

    try {
        return Invoke-WebRequest @parameters
    } catch {
        if ($NoRedirection -and $_.Exception.Response) {
            return [pscustomobject]@{
                StatusCode = [int]$_.Exception.Response.StatusCode
                Headers = @{}
                Content = ''
            }
        }

        throw
    }
}

function Test-SampleSite {
    param(
        [string]$Name,
        [string]$WebPath,
        [int]$Port,
        [string]$Theme
    )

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
                throw "$Name IIS Express exited before becoming ready (exit code $($process.ExitCode))."
            }

            try {
                $probe = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login"
                if ($probe.StatusCode -eq 200) {
                    $ready = $true
                    break
                }
            } catch {
                # Site still starting.
            }

            Start-Sleep -Milliseconds 500
        }

        Assert-Condition $ready "$Name did not become ready on $baseUrl."

        $loginPage = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login"
        $loginHtml = Get-ResponseText $loginPage
        Assert-Condition ($loginPage.StatusCode -eq 200) "$Name login page returned $($loginPage.StatusCode)."
        $correlationId = [string]$loginPage.Headers['X-Correlation-Id']
        Assert-Condition (-not [string]::IsNullOrWhiteSpace($correlationId)) "$Name response is missing the X-Correlation-Id header."
        Assert-Condition ($loginHtml -match 'SampleApp') "$Name login page does not contain branding."
        if ($Theme -eq 'basic') {
            Assert-Condition ($loginHtml -match 'abp-account-layout') "$Name login page does not use the Basic account layout."
        } else {
            Assert-Condition ($loginHtml -match 'login-page') "$Name login page does not use the AdminLTE account layout."
        }

        $tokenMatch = [regex]::Match($loginHtml, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
        Assert-Condition $tokenMatch.Success "$Name login page does not contain an anti-forgery token."

        $anonymousHandler = [System.Net.Http.HttpClientHandler]::new()
        $anonymousHandler.AllowAutoRedirect = $false
        $anonymousClient = [System.Net.Http.HttpClient]::new($anonymousHandler)
        try {
            $anonymousResponse = $anonymousClient.GetAsync("$baseUrl/Books").GetAwaiter().GetResult()
            $anonymousStatus = [int]$anonymousResponse.StatusCode
            $anonymousLocation = [string]$anonymousResponse.Headers.Location
            $anonymousResponse.Dispose()
        } finally {
            $anonymousClient.Dispose()
            $anonymousHandler.Dispose()
        }
        Assert-Condition ($anonymousStatus -eq 302) "$Name anonymous /Books returned $anonymousStatus instead of a login redirect."
        Assert-Condition ($anonymousLocation -match 'Account/Login') "$Name anonymous /Books redirected to an unexpected location: $anonymousLocation"

        $session = New-Object Microsoft.PowerShell.Commands.WebRequestSession
        $loginGet = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login" -Session $session
        $loginGetHtml = Get-ResponseText $loginGet
        $tokenMatch = [regex]::Match($loginGetHtml, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
        Assert-Condition $tokenMatch.Success "$Name login GET did not return an anti-forgery token."

        $loginPost = Invoke-SmokeRequest -Uri "$baseUrl/Account/Login" -Session $session -Method 'POST' -Body @{
            UserName = $UserName
            Password = $Password
            RememberMe = 'false'
            __RequestVerificationToken = $tokenMatch.Groups[1].Value
        }
        $loginPostHtml = Get-ResponseText $loginPost
        Assert-Condition ($loginPostHtml -notmatch 'Invalid user name or password') "$Name login failed."

        $configurationScript = Invoke-SmokeRequest -Uri "$baseUrl/Abp/ApplicationConfigurationScript" -Session $session
        $configurationScriptText = Get-ResponseText $configurationScript
        Assert-Condition ($configurationScript.StatusCode -eq 200) "$Name application configuration script returned $($configurationScript.StatusCode)."
        Assert-Condition ($configurationScriptText -match "tokenCookieName = 'XSRF-TOKEN'") "$Name application configuration script does not configure the XSRF cookie name."
        Assert-Condition ($configurationScriptText -match "tokenHeaderName = 'RequestVerificationToken'") "$Name application configuration script does not configure the anti-forgery header name."
        $xsrfCookie = $session.Cookies.GetCookies([Uri]$baseUrl)['XSRF-TOKEN']
        Assert-Condition ($null -ne $xsrfCookie) "$Name application configuration script did not set the XSRF-TOKEN cookie."
        Assert-Condition (-not $xsrfCookie.HttpOnly) "$Name XSRF-TOKEN cookie must be readable by JavaScript."

        $homeResponse = Invoke-SmokeRequest -Uri "$baseUrl/" -Session $session
        $homeHtml = Get-ResponseText $homeResponse
        Assert-Condition ($homeResponse.StatusCode -eq 200) "$Name home returned $($homeResponse.StatusCode)."
        Assert-Condition ($homeHtml -match 'SampleApp') "$Name home does not contain application branding."
        Assert-Condition ($homeHtml -match 'Embedded Module UI') "$Name home does not render the embedded module partial view."
        Assert-Condition ($homeHtml -match 'abp/modules/SampleModule/module-ui\.css') "$Name home does not reference the embedded module CSS at the web root."
        Assert-Condition ($homeHtml -match 'abp/modules/SampleModule/module-ui\.js') "$Name home does not reference the embedded module JS at the web root."
        Assert-Condition ($homeHtml -notmatch 'Content/') "$Name home still references the legacy Content folder."
        Assert-Condition ($homeHtml -match 'data-widget-name="SampleBookCount"') "$Name home does not render the sample widget wrapper."
        Assert-Condition ($homeHtml -notmatch 'Could not find the bundle file') "$Name home contains a missing bundle-file error."
        if ($Theme -eq 'basic') {
            Assert-Condition ($homeHtml -match 'abp-application-layout') "$Name home does not use the Basic application layout."
        } else {
            Assert-Condition ($homeHtml -match 'layout-fixed') "$Name home does not use the AdminLTE application layout."
        }

        $moduleCss = Invoke-SmokeRequest -Uri "$baseUrl/abp/modules/SampleModule/module-ui.css"
        $moduleCssText = Get-ResponseText $moduleCss
        Assert-Condition ($moduleCss.StatusCode -eq 200) "$Name embedded module CSS returned $($moduleCss.StatusCode)."
        Assert-Condition ($moduleCssText -match 'module-info-card') "$Name embedded module CSS did not return the expected content."
        Assert-Condition ([string]$moduleCss.Headers['Content-Type'] -match 'text/css') "$Name embedded module CSS has an unexpected content type."
        Assert-Condition ([string]$moduleCss.Headers['X-Content-Type-Options'] -eq 'nosniff') "$Name embedded module CSS is missing static security headers."

        $moduleJs = Invoke-SmokeRequest -Uri "$baseUrl/abp/modules/SampleModule/module-ui.js"
        $moduleJsText = Get-ResponseText $moduleJs
        Assert-Condition ($moduleJs.StatusCode -eq 200) "$Name embedded module JS returned $($moduleJs.StatusCode)."
        Assert-Condition ($moduleJsText -match 'module-info-card') "$Name embedded module JS did not return the expected content."
        Assert-Condition ([string]$moduleJs.Headers['Content-Type'] -match 'javascript') "$Name embedded module JS has an unexpected content type."

        $missingVirtual = Invoke-SmokeRequest -Uri "$baseUrl/abp/modules/SampleModule/missing.css"
        Assert-Condition ($missingVirtual.StatusCode -eq 404) "$Name missing virtual asset returned $($missingVirtual.StatusCode) instead of 404."

        $viewScript = Invoke-SmokeRequest -Uri "$baseUrl/Views/Home/Index.cshtml.js"
        Assert-Condition ($viewScript.StatusCode -eq 200) "$Name view script returned $($viewScript.StatusCode)."
        Assert-Condition ((Get-ResponseText $viewScript).Length -gt 0) "$Name view script is empty."

        $physicalCss = Invoke-SmokeRequest -Uri "$baseUrl/css/sample-book-count-widget.css"
        Assert-Condition ($physicalCss.StatusCode -eq 200) "$Name physical widget CSS returned $($physicalCss.StatusCode)."
        Assert-Condition ([string]$physicalCss.Headers['X-Content-Type-Options'] -eq 'nosniff') "$Name physical widget CSS is missing static security headers."

        $directWebRoot = Invoke-SmokeRequest -Uri "$baseUrl/wwwroot/css/sample-book-count-widget.css"
        Assert-Condition ($directWebRoot.StatusCode -eq 404) "$Name /wwwroot direct URL returned $($directWebRoot.StatusCode) instead of 404."

        $legacyContent = Invoke-SmokeRequest -Uri "$baseUrl/Content/css/sample-book-count-widget.css"
        Assert-Condition ($legacyContent.StatusCode -eq 404) "$Name legacy /Content URL returned $($legacyContent.StatusCode) instead of 404."

        $books = Invoke-SmokeRequest -Uri "$baseUrl/Books" -Session $session
        $booksHtml = Get-ResponseText $books
        Assert-Condition ($books.StatusCode -eq 200) "$Name /Books returned $($books.StatusCode)."
        Assert-Condition ($booksHtml -match 'BooksTable') "$Name /Books does not render the books table."
        Assert-Condition ($booksHtml -match 'ExportBooksToExcelButton') "$Name /Books does not render Excel export action."

        $localizedHome = Invoke-SmokeRequest -Uri "$baseUrl/en/" -Session $session
        $localizedHomeHtml = Get-ResponseText $localizedHome
        Assert-Condition ($localizedHome.StatusCode -eq 200) "$Name /en/ returned $($localizedHome.StatusCode)."
        Assert-Condition ($localizedHomeHtml -match 'SampleApp') "$Name /en/ does not contain application branding."
        Assert-Condition ($localizedHomeHtml -match 'href="/en/Books"') "$Name /en/ does not prefix menu links with the route culture."
        $routeCultureCookie = $session.Cookies.GetCookies([Uri]$baseUrl)['.AspNetCore.Culture']
        Assert-Condition ($null -ne $routeCultureCookie) "$Name route culture request did not persist the .AspNetCore.Culture cookie."
        Assert-Condition ($routeCultureCookie.Value -match 'c(%3D|=)en') "$Name route culture cookie has an unexpected value: $($routeCultureCookie.Value)"

        $localizedBooks = Invoke-SmokeRequest -Uri "$baseUrl/en/Books" -Session $session
        $localizedBooksHtml = Get-ResponseText $localizedBooks
        Assert-Condition ($localizedBooks.StatusCode -eq 200) "$Name /en/Books returned $($localizedBooks.StatusCode)."
        Assert-Condition ($localizedBooksHtml -match 'BooksTable') "$Name /en/Books does not render the books table."

        $switchHandler = [System.Net.Http.HttpClientHandler]::new()
        $switchHandler.AllowAutoRedirect = $false
        $switchHandler.UseCookies = $false
        $switchClient = [System.Net.Http.HttpClient]::new($switchHandler)
        try {
            $switchResponse = $switchClient.GetAsync(
                "$baseUrl/Abp/Languages/Switch?culture=en&uiCulture=en&returnUrl=%2Fen%2FBooks"
            ).GetAwaiter().GetResult()
            $switchStatus = [int]$switchResponse.StatusCode
            $switchLocation = [string]$switchResponse.Headers.Location
            $switchCookies = ($switchResponse.Headers.GetValues('Set-Cookie') -join '; ')
            $switchResponse.Dispose()
        } finally {
            $switchClient.Dispose()
            $switchHandler.Dispose()
        }
        Assert-Condition ($switchStatus -eq 302) "$Name language switch returned $switchStatus instead of a redirect."
        Assert-Condition ($switchLocation -match '/en/Books') "$Name language switch redirected to an unexpected location: $switchLocation"
        Assert-Condition ($switchCookies -match 'Abp\.Localization\.CultureName=en') "$Name language switch did not set the legacy culture cookie."
        Assert-Condition ($switchCookies -match '\.AspNetCore\.Culture=') "$Name language switch did not set the .AspNetCore.Culture cookie."

        $authors = Invoke-SmokeRequest -Uri "$baseUrl/Authors" -Session $session
        Assert-Condition ($authors.StatusCode -eq 200) "$Name /Authors returned $($authors.StatusCode)."
        Assert-Condition ((Get-ResponseText $authors) -match 'AuthorsTable') "$Name /Authors does not render the authors table."

        $jobs = Invoke-SmokeRequest -Uri "$baseUrl/Jobs" -Session $session
        $jobsHtml = Get-ResponseText $jobs
        Assert-Condition ($jobs.StatusCode -eq 200) "$Name /Jobs returned $($jobs.StatusCode)."
        Assert-Condition ($jobsHtml -match 'EnqueueBookReportButton') "$Name /Jobs does not render the enqueue form."

        if (-not [string]::IsNullOrWhiteSpace($TestReportEmail)) {
            $jobTokenMatch = [regex]::Match($jobsHtml, 'name="__RequestVerificationToken"[^>]*value="([^"]+)"')
            Assert-Condition $jobTokenMatch.Success "$Name /Jobs did not return an anti-forgery token."

            $enqueue = Invoke-SmokeRequest -Uri "$baseUrl/Jobs/Enqueue" -Session $session -Method 'POST' -Body @{
                Email = $TestReportEmail
                __RequestVerificationToken = $jobTokenMatch.Groups[1].Value
            }
            $enqueueHtml = Get-ResponseText $enqueue
            Assert-Condition ($enqueue.StatusCode -eq 200) "$Name /Jobs/Enqueue returned $($enqueue.StatusCode)."
            Assert-Condition ($enqueueHtml -match 'Book report job enqueued') "$Name /Jobs/Enqueue did not report success."

            if (-not [string]::IsNullOrWhiteSpace($MailpitApiUrl)) {
                $mailFound = $false
                for ($attempt = 0; $attempt -lt 40; $attempt++) {
                    Start-Sleep -Milliseconds 500
                    $messagesResponse = Invoke-WebRequest -Uri ($MailpitApiUrl.TrimEnd('/') + '/api/v1/messages?limit=50') -SkipHttpErrorCheck -TimeoutSec 15
                    $messagesText = Get-ResponseText $messagesResponse
                    if ($messagesText -match [regex]::Escape($TestReportEmail) -and $messagesText -match 'SampleApp book report') {
                        $mailFound = $true
                        break
                    }
                }

                Assert-Condition $mailFound "$Name report email was not received by Mailpit at $MailpitApiUrl."
                Write-Host "[PASS] $Name report email delivered to $TestReportEmail via Mailpit"
            }
        }

        $virtualFiles = Invoke-SmokeRequest -Uri "$baseUrl/VirtualFiles" -Session $session
        Assert-Condition ($virtualFiles.StatusCode -eq 200) "$Name /VirtualFiles returned $($virtualFiles.StatusCode)."
        Assert-Condition ((Get-ResponseText $virtualFiles) -match 'VirtualFilesTable') "$Name /VirtualFiles does not render the virtual files table."

        $api = Invoke-SmokeRequest -Uri "$baseUrl/api/app/book" -Session $session
        $apiText = Get-ResponseText $api
        Assert-Condition ($api.StatusCode -eq 200) "$Name /api/app/book returned $($api.StatusCode)."
        Assert-Condition ($apiText -match '"items"') "$Name /api/app/book did not return the list envelope."

        $configScript = Invoke-SmokeRequest -Uri "$baseUrl/Abp/ApplicationConfigurationScript" -Session $session
        Assert-Condition ($configScript.StatusCode -eq 200) "$Name application configuration script returned $($configScript.StatusCode)."
        $configScriptText = Get-ResponseText $configScript
        Assert-Condition ($configScriptText -match '"currentUser"') "$Name application configuration script is missing currentUser."
        Assert-Condition ($configScriptText -match '"isAuthenticated":true') "$Name application configuration script does not reflect the authenticated session."
        Assert-Condition ($configScriptText -match ('"userName":"' + [regex]::Escape($UserName) + '"')) "$Name application configuration script is missing the current user name."

        $notFound = Invoke-SmokeRequest -Uri "$baseUrl/does-not-exist" -Session $session
        $notFoundHtml = Get-ResponseText $notFound
        Assert-Condition ($notFound.StatusCode -eq 404) "$Name missing route returned $($notFound.StatusCode) instead of 404."
        Assert-Condition ($notFoundHtml -match '404') "$Name missing route did not render the not-found page."

        Write-Host "[PASS] $Name ($Theme) on $baseUrl"
    } finally {
        $env:ASPNETCORE_ENVIRONMENT = $previousEnvironment
        $env:DOTNET_ENVIRONMENT = $previousDotnetEnvironment

        if ($process -and -not $process.HasExited) {
            Stop-Process -Id $process.Id -Force -ErrorAction SilentlyContinue
        }
    }
}

if (-not $SkipBasic) {
    Test-SampleSite -Name 'Sample Basic Theme' -WebPath $BasicWebPath -Port $BasicPort -Theme 'basic'
}

if (-not $SkipAdminLte) {
    Test-SampleSite -Name 'Sample AdminLTE Theme' -WebPath $AdminLteWebPath -Port $AdminLtePort -Theme 'adminlte'
}
