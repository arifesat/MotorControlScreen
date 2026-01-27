# GEMINI.md

## Project Overview

This is a .NET 10 WPF application for controlling motors. The project is named `MotorControlScreen` and appears to be in the early stages of development. The user interface is built using WPF (Windows Presentation Foundation) and the application logic is written in C#.

The project structure suggests an intention to use the Model-View-ViewModel (MVVM) pattern, with folders for `Model`, `View`, and `ViewModel`. However, the `View/UserControls/MotorControlView.xaml` is currently defined as a `Window` rather than a `UserControl`, and it contains the main UI elements. The `MainWindow.xaml` is currently empty.

The main user interface allows the user to:
*   Select a motor from a dropdown.
*   Specify the number of steps for the motor.
*   Select a serial port.

## Building and Running

This is a standard .NET project. You can build and run it using either Visual Studio or the .NET CLI.

**Using .NET CLI:**

1.  **Restore dependencies:**
    ```bash
    dotnet restore
    ```

2.  **Build the project:**
    ```bash
    dotnet build
    ```

3.  **Run the application:**
    ```bash
    dotnet run
    ```

## Development Conventions

*   **Framework:** .NET 10.0 with WPF.
*   **Language:** C#
*   **Project Structure:** The project seems to be aiming for an MVVM architecture, but it is not fully implemented yet.
*   **UI:** The user interface is defined in `.xaml` files. The event handlers are in the code-behind files (`.xaml.cs`).
*   **Dependencies:** The project uses the standard .NET and WPF libraries. There are no external dependencies listed in the `.csproj` file.


##User Definition

We will be building a component for a project that controls some motors with STM32. Our component will be used for testing the motor rotations. We will have inputs for motor selection, how many steps, which serial port etc. and we must use device instance path to determine the device. When applied it should send signal to work to the motor.