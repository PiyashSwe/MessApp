import { useState } from 'react';
import {
  ActivityIndicator,
  Keyboard,
  KeyboardAvoidingView,
  Platform,
  Pressable,
  ScrollView,
  StyleSheet,
  Text,
  TextInput,
  View,
} from 'react-native';
import { StatusBar } from 'expo-status-bar';
import * as SecureStore from 'expo-secure-store';

type AuthResponse = {
  token: string;
  expiresAt: string;
  role: string;
  name: string;
};

const API_URL = (process.env.EXPO_PUBLIC_API_URL ?? 'http://10.0.2.2:5008').replace(/\/$/, '');

export default function App() {
  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState('');
  const [account, setAccount] = useState<AuthResponse | null>(null);

  async function signIn() {
    Keyboard.dismiss();
    setError('');

    const cleanPhone = phone.trim();
    if (!cleanPhone || !password) {
      setError('Enter your phone number and password to continue.');
      return;
    }

    setLoading(true);
    try {
      const response = await fetch(`${API_URL}/api/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json', Accept: 'application/json' },
        body: JSON.stringify({ phone: cleanPhone, password }),
      });

      const data = await response.json().catch(() => ({}));
      if (!response.ok) {
        if (response.status === 401) {
          setError('That phone number and password do not match. Try again.');
        } else if (response.status === 400) {
          setError('Check your phone number and password, then try again.');
        } else {
          setError(data.message ?? 'We could not sign you in. Please try again.');
        }
        return;
      }

      const result = data as AuthResponse;
      await SecureStore.setItemAsync('messapp.authToken', result.token);
      setAccount(result);
      setPassword('');
    } catch {
      setError(`Could not reach the server. Check that the API is running at ${API_URL}.`);
    } finally {
      setLoading(false);
    }
  }

  async function signOut() {
    await SecureStore.deleteItemAsync('messapp.authToken');
    setAccount(null);
  }

  return (
    <View style={styles.screen}>
      <StatusBar style="dark" />
      <KeyboardAvoidingView
        style={styles.flex}
        behavior={Platform.OS === 'ios' ? 'padding' : undefined}
      >
        <ScrollView
          contentContainerStyle={styles.scrollContent}
          keyboardShouldPersistTaps="handled"
        >
          <View style={styles.topBar}>
            <View style={styles.brandMark}><Text style={styles.brandMarkText}>M</Text></View>
            <Text style={styles.brandName}>mess<Text style={styles.brandAccent}>mate</Text></Text>
            <View style={styles.topBarSpacer} />
            <View style={styles.onlineDot} />
            <Text style={styles.topBarLabel}>YOUR MESS, IN SYNC</Text>
          </View>

          <View style={styles.hero}>
            <View style={styles.eyebrow}><View style={styles.eyebrowLine} /><Text style={styles.eyebrowText}>WELCOME BACK</Text></View>
            <Text style={styles.title}>{account ? 'You’re signed in.' : 'Good to see\nyou again.'}</Text>
            <Text style={styles.subtitle}>
              {account
                ? 'Your mess is right where you left it.'
                : 'Sign in to pick up where your mess left off.'}
            </Text>
          </View>

          {account ? (
            <View style={styles.signedInCard}>
              <View style={styles.avatar}><Text style={styles.avatarText}>{account.name.slice(0, 1).toUpperCase()}</Text></View>
              <Text style={styles.signedInLabel}>SIGNED IN AS</Text>
              <Text style={styles.signedInName}>{account.name}</Text>
              <View style={styles.rolePill}><Text style={styles.roleText}>{account.role.toUpperCase()}</Text></View>
              <Pressable onPress={signOut} style={styles.secondaryButton}>
                <Text style={styles.secondaryButtonText}>Sign out</Text>
              </Pressable>
            </View>
          ) : (
            <View style={styles.formCard}>
              <Text style={styles.formHeading}>Sign in to your account</Text>
              <Text style={styles.formHint}>Use the phone number registered with your mess.</Text>

              <Text style={styles.label}>PHONE NUMBER</Text>
              <View style={styles.inputWrap}>
                <Text style={styles.inputPrefix}>+88</Text>
                <View style={styles.inputDivider} />
                <TextInput
                  accessibilityLabel="Phone number"
                  autoComplete="tel"
                  keyboardType="phone-pad"
                  maxLength={20}
                  onChangeText={setPhone}
                  onSubmitEditing={signIn}
                  placeholder="01XXXXXXXXX"
                  placeholderTextColor="#9AA39E"
                  returnKeyType="next"
                  style={styles.input}
                  value={phone}
                />
              </View>

              <View style={styles.passwordLabelRow}>
                <Text style={styles.label}>PASSWORD</Text>
              </View>
              <View style={styles.inputWrap}>
                <TextInput
                  accessibilityLabel="Password"
                  autoCapitalize="none"
                  autoComplete="current-password"
                  onChangeText={setPassword}
                  onSubmitEditing={signIn}
                  placeholder="Enter your password"
                  placeholderTextColor="#9AA39E"
                  returnKeyType="go"
                  secureTextEntry={!showPassword}
                  style={styles.input}
                  value={password}
                />
                <Pressable accessibilityRole="button" onPress={() => setShowPassword(!showPassword)} hitSlop={10}>
                  <Text style={styles.showPassword}>{showPassword ? 'HIDE' : 'SHOW'}</Text>
                </Pressable>
              </View>

              {error ? (
                <View accessibilityLiveRegion="polite" style={styles.errorBox}>
                  <Text style={styles.errorMark}>!</Text>
                  <Text style={styles.errorText}>{error}</Text>
                </View>
              ) : null}

              <Pressable
                accessibilityRole="button"
                disabled={loading}
                onPress={signIn}
                style={({ pressed }) => [styles.primaryButton, pressed && !loading && styles.buttonPressed, loading && styles.buttonDisabled]}
              >
                {loading ? <ActivityIndicator color="#FFFFFF" /> : <Text style={styles.primaryButtonText}>Sign in  →</Text>}
              </Pressable>

              <View style={styles.secureNote}>
                <Text style={styles.lockIcon}>▣</Text>
                <Text style={styles.secureText}>Your account details are kept secure.</Text>
              </View>
            </View>
          )}

          <View style={styles.footer}>
            <Text style={styles.footerText}>NEED AN ACCOUNT? </Text>
            <Text style={styles.footerDetail}>Ask your mess manager to add you.</Text>
          </View>
        </ScrollView>
      </KeyboardAvoidingView>
    </View>
  );
}

const styles = StyleSheet.create({
  flex: { flex: 1 },
  screen: { flex: 1, backgroundColor: '#F5F6F1' },
  scrollContent: { flexGrow: 1, paddingHorizontal: 24, paddingTop: 18, paddingBottom: 28, maxWidth: 560, width: '100%', alignSelf: 'center' },
  topBar: { height: 48, flexDirection: 'row', alignItems: 'center' },
  brandMark: { width: 34, height: 34, borderRadius: 11, backgroundColor: '#174D3A', alignItems: 'center', justifyContent: 'center', marginRight: 9 },
  brandMarkText: { color: '#FFFFFF', fontSize: 18, fontWeight: '800' },
  brandName: { color: '#18392D', fontSize: 19, fontWeight: '800', letterSpacing: -0.7 },
  brandAccent: { color: '#78A75A' },
  topBarSpacer: { flex: 1 },
  onlineDot: { width: 7, height: 7, borderRadius: 4, backgroundColor: '#78A75A', marginRight: 7 },
  topBarLabel: { color: '#819087', fontSize: 9, fontWeight: '700', letterSpacing: 1.1 },
  hero: { paddingTop: 58, paddingBottom: 30 },
  eyebrow: { flexDirection: 'row', alignItems: 'center', marginBottom: 16 },
  eyebrowLine: { width: 22, height: 2, backgroundColor: '#78A75A', marginRight: 9 },
  eyebrowText: { color: '#59814A', fontSize: 10, fontWeight: '800', letterSpacing: 1.7 },
  title: { color: '#18392D', fontSize: 39, lineHeight: 44, fontWeight: '800', letterSpacing: -1.7 },
  subtitle: { color: '#728078', fontSize: 14, lineHeight: 21, marginTop: 12 },
  formCard: { backgroundColor: '#FFFFFF', borderRadius: 22, padding: 22, borderWidth: 1, borderColor: '#E8EBE5', shadowColor: '#18392D', shadowOpacity: 0.05, shadowRadius: 18, shadowOffset: { width: 0, height: 8 }, elevation: 2 },
  formHeading: { color: '#18392D', fontSize: 18, fontWeight: '750' },
  formHint: { color: '#859088', fontSize: 12, marginTop: 6, marginBottom: 26 },
  label: { color: '#5F7067', fontSize: 9, fontWeight: '800', letterSpacing: 1.4, marginBottom: 9 },
  inputWrap: { height: 54, borderWidth: 1, borderColor: '#E2E7E0', borderRadius: 12, paddingHorizontal: 14, flexDirection: 'row', alignItems: 'center', backgroundColor: '#FCFDFB', marginBottom: 20 },
  inputPrefix: { color: '#668071', fontSize: 13, fontWeight: '700' },
  inputDivider: { width: 1, height: 20, backgroundColor: '#E1E7E1', marginHorizontal: 12 },
  input: { flex: 1, height: '100%', color: '#18392D', fontSize: 14 },
  passwordLabelRow: { flexDirection: 'row', justifyContent: 'space-between' },
  showPassword: { color: '#59814A', fontSize: 9, fontWeight: '800', letterSpacing: 1, paddingVertical: 8, paddingLeft: 10 },
  errorBox: { backgroundColor: '#FFF2EF', borderColor: '#F4D5CE', borderWidth: 1, borderRadius: 10, padding: 11, flexDirection: 'row', alignItems: 'center', marginTop: -3, marginBottom: 15 },
  errorMark: { color: '#B74E3D', fontWeight: '800', marginRight: 8 },
  errorText: { color: '#9A4033', fontSize: 12, lineHeight: 17, flex: 1 },
  primaryButton: { height: 54, backgroundColor: '#174D3A', borderRadius: 12, alignItems: 'center', justifyContent: 'center', marginTop: 3 },
  primaryButtonText: { color: '#FFFFFF', fontSize: 14, fontWeight: '800', letterSpacing: 0.2 },
  buttonPressed: { backgroundColor: '#103D2D', transform: [{ scale: 0.99 }] },
  buttonDisabled: { opacity: 0.72 },
  secureNote: { flexDirection: 'row', alignItems: 'center', justifyContent: 'center', marginTop: 17 },
  lockIcon: { color: '#729078', fontSize: 11, marginRight: 7 },
  secureText: { color: '#879189', fontSize: 10 },
  signedInCard: { backgroundColor: '#FFFFFF', borderRadius: 22, padding: 25, borderWidth: 1, borderColor: '#E8EBE5', alignItems: 'center' },
  avatar: { width: 62, height: 62, borderRadius: 31, backgroundColor: '#EAF1E6', alignItems: 'center', justifyContent: 'center', marginBottom: 17 },
  avatarText: { color: '#427246', fontSize: 25, fontWeight: '800' },
  signedInLabel: { color: '#819087', fontSize: 9, fontWeight: '800', letterSpacing: 1.5 },
  signedInName: { color: '#18392D', fontSize: 23, fontWeight: '800', marginTop: 5 },
  rolePill: { backgroundColor: '#EDF4E9', borderRadius: 20, paddingHorizontal: 12, paddingVertical: 6, marginTop: 12 },
  roleText: { color: '#527A46', fontSize: 9, fontWeight: '800', letterSpacing: 1 },
  secondaryButton: { borderWidth: 1, borderColor: '#DCE4DC', borderRadius: 11, paddingVertical: 13, width: '100%', alignItems: 'center', marginTop: 25 },
  secondaryButtonText: { color: '#355B46', fontWeight: '700', fontSize: 13 },
  footer: { alignItems: 'center', justifyContent: 'center', marginTop: 25 },
  footerText: { color: '#819087', fontSize: 9, fontWeight: '800', letterSpacing: 1.2, marginBottom: 5 },
  footerDetail: { color: '#758078', fontSize: 11 },
});
