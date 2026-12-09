# MessApp mobile login

This is an Expo + React Native login screen for the existing MessApp API. It calls `POST /api/auth/login` with `{ "phone": "...", "password": "..." }`, matching the API's login request, and stores the returned JWT with Expo SecureStore.

## Run it

1. Install Node.js LTS.
2. In this folder, install the packages with `npm install`.
3. Start the API from the repository root with `dotnet run --project MessApp.API --launch-profile http`.
4. Start Expo with `npx expo start` and open it in an Android emulator or Expo Go.

The default API address is `http://10.0.2.2:5008`, which points from the Android emulator to the computer running the API. For a physical phone, create a `.env` file from `.env.example`, set `EXPO_PUBLIC_API_URL` to your computer's local network IP (for example `http://192.168.1.25:5008`), and restart Expo. Make sure the phone and computer are on the same Wi-Fi network and that the computer's firewall allows the API port.

The API only allows login for an account that already exists. A manager needs to create the member account first.
