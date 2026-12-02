pipeline {
    agent any

    options {
        timestamps()
        timeout(time: 60, unit: 'MINUTES')
        buildDiscarder(logRotator(numToKeepStr: '20', artifactNumToKeepStr: '20'))
        disableConcurrentBuilds()
    }

    parameters {
        choice(
            name: 'SUITE',
            choices: ['all', 'api', 'unit', 'ui'],
            description: 'Which NUnit category to run. "all" runs the complete suite; pick api/unit/ui for a focused run.'
        )
        string(
            name: 'BASE_URL',
            defaultValue: 'http://localhost:3000',
            description: 'URL of OWASP Juice Shop as seen from the Jenkins machine.'
        )
        booleanParam(
            name: 'HEADLESS',
            defaultValue: true,
            description: 'Run Chrome headless. Keep enabled when Jenkins runs as a Windows service.'
        )
    }

    environment {
        TestSettings__Environment = 'local'
        TestSettings__BaseUrl     = "${params.BASE_URL}"
        TestSettings__Browser     = 'chrome'
        TestSettings__Headless    = "${params.HEADLESS}"

        // Allure.NUnit writes here because allureConfig.json is copied to the
        // test output directory and contains "directory": "allure-results".
        ALLURE_RESULTS = 'SeniorCQCAssignment.Tests/bin/Release/net10.0/allure-results'

        // Name of the JDK tool configured in Manage Jenkins -> Tools.
        // Allure Commandline needs a Java runtime; this is passed to the allure step.
        ALLURE_JDK = 'jdk21'
    }

    stages {
        stage('Checkout') {
            steps {
                checkout scm
                echo "Building branch '${env.GIT_BRANCH}' at commit ${env.GIT_COMMIT}"
            }
        }

        stage('Verify tools') {
            steps {
                bat 'dotnet --info'
                bat 'git --version'
            }
        }

        stage('Verify Juice Shop') {
            steps {
                // curl.exe ships with Windows 10/11. -f fails on connection or HTTP errors.
                bat '''
                    curl -f -s -o NUL --max-time 15 %TestSettings__BaseUrl%
                    if errorlevel 1 (
                        echo Juice Shop is NOT reachable at %TestSettings__BaseUrl%.
                        echo Start it first: docker run -d -p 3000:3000 bkimminich/juice-shop:v17.1.1
                        exit /b 1
                    )
                    echo Juice Shop is reachable at %TestSettings__BaseUrl%.
                '''
            }
        }

        stage('Clean previous results') {
            steps {
                bat '''
                    if exist "TestResults" rmdir /s /q "TestResults"
                    if exist "SeniorCQCAssignment.Tests\\bin\\Release\\net10.0\\allure-results" rmdir /s /q "SeniorCQCAssignment.Tests\\bin\\Release\\net10.0\\allure-results"
                    exit /b 0
                '''
            }
        }

        stage('Build') {
            steps {
                bat 'dotnet build SeniorCQCAssignment.slnx -c Release --nologo'
            }
        }

        stage('Test') {
            steps {
                script {
                    def filter = params.SUITE == 'all' ? '' : "--filter \"Category=${params.SUITE}\""
                    bat "dotnet test SeniorCQCAssignment.slnx -c Release --no-build --nologo ${filter} --logger \"trx;LogFileName=results.trx\" --results-directory TestResults"
                }
            }
        }
    }

    post {
        always {
            echo 'Collecting artefacts...'

            archiveArtifacts artifacts: 'TestResults/*.trx,SeniorCQCAssignment.Tests/bin/Release/net10.0/allure-results/**/*', allowEmptyArchive: true

            script {
                if (fileExists(env.ALLURE_RESULTS)) {
                    allure(
                        includeProperties: false,
                        jdk: env.ALLURE_JDK,
                        reportBuildPolicy: 'ALWAYS',
                        // Known-defect tests are Assert.Inconclusive, which Allure
                        // reports as "broken". Keep the build result decided by
                        // dotnet test instead of downgrading it to UNSTABLE.
                        resultPolicy: 'LEAVE_AS_IS',
                        results: [[path: env.ALLURE_RESULTS]]
                    )
                } else {
                    echo "No Allure results found at ${env.ALLURE_RESULTS} - skipping report."
                }
            }
        }

        success {
            echo 'Pipeline finished successfully. Open "Allure Report" in the build menu.'
        }

        failure {
            echo 'Pipeline failed. Check the Test stage output, the archived TRX file, and the Allure report.'
        }
    }
}
