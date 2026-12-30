<!-- TABLE OF CONTENTS -->
<details>
  <summary>Table of Contents</summary>
  <ol>
    <li>
      <a href="#about-the-project">About The Project</a>
      <ul>
        <li><a href="#built-with">Built With</a></li>
      </ul>
    </li>
    <li>
      <a href="#getting-started">Getting Started</a>
      <ul>
        <li><a href="#prerequisites">Prerequisites</a></li>
        <li><a href="#installation">Installation</a></li>
      </ul>
    </li>
    <li><a href="#usage">Usage</a></li>
    <li><a href="#roadmap">Roadmap</a></li>
    <li><a href="#contributing">Contributing</a></li>
    <li><a href="#license">License</a></li>
    <li><a href="#contact">Contact</a></li>
    <li><a href="#acknowledgments">Acknowledgments</a></li>
  </ol>
</details>



<!-- ABOUT THE PROJECT -->
## About SumoPoolManager

SumoPoolManager calculates pool scores through a selected day of a basho tournament. Participants choose rikishi, and the application combines their selections with the daily Makuuchi bout results from the Sumo API.

The solution includes a plain .NET 10 class library that contains the pool models and score-calculation services, and a Windows Forms application for CSV pool files. It also supports replacement rikishi and manually entered injuries, and can export the final ranking as CSV or text.



### Built With

- [.NET 10](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- [Windows Forms](https://learn.microsoft.com/dotnet/desktop/winforms/) for the graphical interface
- [CsvHelper](https://joshclose.github.io/CsvHelper/) for CSV imports and exports
- [Sumo API](https://www.sumo-api.com/api-guide) for tournament results

### Latest Update

The latest update replaces HTML scraping with the Sumo API, upgrades the solution to .NET 10, adds injured-rikishi entry and replacement handling, adds short and long text exports, and converts `SumoPoolManager` from a console tool to a reusable class library.

<!-- GETTING STARTED -->
## Getting Started

Follow these steps to build SumoPoolManager locally.

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)
- Windows 10 or later for `WinFormsApp2`
- Visual Studio or another compatible .NET 10 development environment

### Installation

1. Clone the repository:
   ```sh
   git clone https://github.com/MrMelick-lab/SumoPoolManager.git
   ```
2. Open `SumoPoolManager.sln` in Visual Studio.
3. Restore dependencies and build the solution.

Build the class library with:

```sh
dotnet build SumoPoolManager/SumoPoolManager.csproj
```

The build produces `SumoPoolManager.dll` under the library project's `bin` directory.

<p align="right">(<a href="#readme-top">back to top</a>)</p>

<!-- USAGE EXAMPLES -->
## Usage

The Windows Forms application is the graphical frontend for the library. It accepts a CSV pool file and lets you calculate scores through a tournament day from 1 to 15.

`TimestampId` is the basho identifier in `YYYYMM` format. For example, the January 2023 basho uses `202301`. Library consumers can also deserialize pool data using the `Pool` model and the JSON structure below.

The Windows Forms application can open a CSV pool, calculate a score through the selected day, enter injured rikishi chronologically, and export the results as short or long text files. It also writes `resultatPool.csv` after calculation.

The pool CSV import supports up to two replacement rikishi per participant (the `RikishiReplacement1` and `RikishiReplacement2` columns). For absent starters on the selected day, the first replacement is assigned to the first absent starter in the starting lineup, then the second replacement to the next absent starter. A replacement already in the starting lineup cannot be used again. If more than two starters are absent, the remaining starters keep their own scores. Substitution details are shown in the results and included in `resultatPool.csv`. JSON pools can use the same rule by adding replacement entries to `Rikishis` and setting `IsReplacement` to `true` on each one.

Example JSON schema for a library `Pool` model:

```json
{
  "type": "object",
  "properties": {
    "TimestampId": {
      "type": "string"
    },
    "Participants": {
      "type": "array",
      "items": {
        "type": "object",
        "properties": {
          "Name": {
            "type": "string"
          },
          "Rikishis": {
            "type": "array",
            "items": {
              "type": "object",
              "properties": {
                "Name": {
                  "type": "string"
                },
                "IsReplacement": {
                  "type": "boolean"
                }
              },
              "required": [
                "Name"
              ]
            }
          }
        },
        "required": [
          "Name",
          "Rikishis"
        ]
      }
    }
  },
  "required": [
    "TimestampId",
    "Participants"
  ]
}
```


<p align="right">(<a href="#readme-top">back to top</a>)</p>



<!-- ROADMAP -->
## Roadmap
- [x] Add a Windows Forms GUI
- [x] Export results as CSV
- [x] Add short and long text result exports
- [ ] Extend GUI pool creation and editing workflows
- [ ] Add automated CI and release packages

See the [open issues](https://github.com/MrMelick-lab/SumoPoolManager/issues) for proposed features and known issues.

<p align="right">(<a href="#readme-top">back to top</a>)</p>



<!-- CONTRIBUTING -->
## Contributing

Contributions are what make the open source community such an amazing place to learn, inspire, and create. Any contributions you make are **greatly appreciated**.

If you have a suggestion that would make this better, please fork the repo and create a pull request. You can also simply open an issue with the tag "enhancement".
Don't forget to give the project a star! Thanks again!

1. Fork the Project
2. Create your Feature Branch (`git checkout -b feature/AmazingFeature`)
3. Commit your Changes (`git commit -m 'Add some AmazingFeature'`)
4. Push to the Branch (`git push origin feature/AmazingFeature`)
5. Open a Pull Request

<p align="right">(<a href="#readme-top">back to top</a>)</p>



<!-- LICENSE -->
## License

Distributed under the MIT License.

<p align="right">(<a href="#readme-top">back to top</a>)</p>



<!-- CONTACT -->
## Contact

Project Link: [https://github.com/MrMelick-lab/SumoPoolManager](https://github.com/MrMelick-lab/SumoPoolManager)

<p align="right">(<a href="#readme-top">back to top</a>)</p>



<!-- ACKNOWLEDGMENTS -->
## Acknowledgments

Project resources:

* [.NET](https://dotnet.microsoft.com/) and Windows Forms
* [Sumo API](https://www.sumo-api.com/)
* [CsvHelper](https://joshclose.github.io/CsvHelper/)

<p align="right">(<a href="#readme-top">back to top</a>)</p>

