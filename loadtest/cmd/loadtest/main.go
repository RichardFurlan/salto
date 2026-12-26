package main

import (
	"bufio"
	"bytes"
	"context"
	"encoding/json"
	"errors"
	"flag"
	"fmt"
	"io"
	"math/rand"
	"net/http"
	"os"
	"sort"
	"strings"
	"sync"
	"sync/atomic"
	"time"
)

type commonConfig struct {
	baseURL     string
	rate        float64
	duration    time.Duration
	concurrency int
	timeout     time.Duration
}

type redirectConfig struct {
	common       commonConfig
	codes        []string
	distribution string
	hotRatio     float64
	hotCode      string
}

type createConfig struct {
	common      commonConfig
	urlTemplate string
	token       string
	start       int
	out         string
}

type result struct {
	status  int
	latency time.Duration
	err     string
	created *createResult
}

type createResult struct {
	RequestID string `json:"requestId"`
	Status    string `json:"status"`
	LongURL   string `json:"longUrl"`
}

type report struct {
	total     int64
	successes int64
	failures  int64
	realRPS   float64
	p50       time.Duration
	p95       time.Duration
	p99       time.Duration
	statuses  map[int]int64
	errors    map[string]int64
	notes     []string
}

func main() {
	if len(os.Args) < 2 {
		usage()
		os.Exit(2)
	}

	mode := os.Args[1]
	args := os.Args[2:]
	// backward compat: old flags style => redirect
	if strings.HasPrefix(mode, "-") {
		mode = "redirect"
		args = os.Args[1:]
	}

	switch mode {
	case "redirect", "click", "clicks":
		cfg, err := parseRedirectConfig(args)
		exitOnErr(err)
		rep := runRedirect(cfg)
		printReport("redirect", cfg.common, rep, fmt.Sprintf("codigos=%d distribuicao=%s", len(cfg.codes), cfg.distribution))
		exitOnFailures(rep)
	case "create":
		cfg, err := parseCreateConfig(args)
		exitOnErr(err)
		rep, created := runCreate(cfg)
		if cfg.out != "" {
			if err := writeLines(cfg.out, created); err != nil {
				fmt.Fprintln(os.Stderr, "erro ao salvar códigos/requestIds:", err)
				os.Exit(1)
			}
			rep.notes = append(rep.notes, fmt.Sprintf("requestIds salvos em: %s (%d)", cfg.out, len(created)))
		}
		printReport("create", cfg.common, rep, fmt.Sprintf("template=%s", cfg.urlTemplate))
		exitOnFailures(rep)
	case "help", "-h", "--help":
		usage()
	default:
		fmt.Fprintf(os.Stderr, "modo desconhecido: %s\n\n", mode)
		usage()
		os.Exit(2)
	}
}

func usage() {
	fmt.Println("Salto loadtest")
	fmt.Println()
	fmt.Println("Modos:")
	fmt.Println("  redirect   Testa GET /{code} (caminho de leitura/cliques)")
	fmt.Println("  create     Testa POST /api/links (criação assíncrona, 202)")
	fmt.Println()
	fmt.Println("Exemplos:")
	fmt.Println("  go run ./cmd/loadtest redirect --base-url http://localhost:8080 --codes Ab12xYz,Bc34dEf --rate 100 --duration 30s")
	fmt.Println("  go run ./cmd/loadtest create --base-url http://localhost:8080 --token <JWT> --url-template https://example.com/item/{n} --rate 100 --duration 30s --out requests.txt")
	fmt.Println()
	fmt.Println("Dica: para verificar criação sem perda, compare 202 aceitos com o total de linhas em links/link_requests no banco após a fila drenar.")
}

func exitOnErr(err error) {
	if err == nil {
		return
	}
	fmt.Fprintln(os.Stderr, "erro:", err)
	os.Exit(2)
}

func exitOnFailures(rep report) {
	if rep.failures > 0 {
		os.Exit(1)
	}
}

func parseCommon(fs *flag.FlagSet, baseURL *string, rate *float64, duration *time.Duration, concurrency *int, timeout *time.Duration) {
	fs.StringVar(baseURL, "base-url", "http://localhost:8080", "URL base da aplicacao")
	fs.Float64Var(rate, "rate", 100, "Taxa alvo de chegada em requisicoes por segundo")
	fs.DurationVar(duration, "duration", 30*time.Second, "Duracao do teste")
	fs.IntVar(concurrency, "concurrency", 200, "Maximo de requisicoes em voo")
	fs.DurationVar(timeout, "timeout", 10*time.Second, "Timeout por requisicao")
}

func validateCommon(c commonConfig) error {
	if c.rate <= 0 {
		return errors.New("--rate deve ser maior que zero")
	}
	if c.duration <= 0 {
		return errors.New("--duration deve ser maior que zero")
	}
	if c.concurrency <= 0 {
		return errors.New("--concurrency deve ser maior que zero")
	}
	if c.timeout <= 0 {
		return errors.New("--timeout deve ser maior que zero")
	}
	return nil
}

func parseRedirectConfig(args []string) (redirectConfig, error) {
	fs := flag.NewFlagSet("redirect", flag.ContinueOnError)
	fs.SetOutput(io.Discard)
	var c commonConfig
	parseCommon(fs, &c.baseURL, &c.rate, &c.duration, &c.concurrency, &c.timeout)
	codesRaw := fs.String("codes", "", "Lista de codigos separados por virgula")
	codesFile := fs.String("codes-file", "", "Arquivo com um codigo por linha")
	distribution := fs.String("distribution", "uniform", "Distribuicao: uniform ou hot")
	hotRatio := fs.Float64("hot-ratio", 0.9, "Proporcao no codigo quente (0 < r <= 1)")
	hotCode := fs.String("hot-code", "", "Codigo quente (padrao: primeiro)")
	if err := fs.Parse(args); err != nil {
		return redirectConfig{}, err
	}
	if err := validateCommon(c); err != nil {
		return redirectConfig{}, err
	}
	codes, err := loadCodes(*codesRaw, *codesFile)
	if err != nil {
		return redirectConfig{}, err
	}
	if len(codes) == 0 {
		return redirectConfig{}, errors.New("informe ao menos um codigo com --codes ou --codes-file")
	}
	dist := strings.ToLower(strings.TrimSpace(*distribution))
	if dist != "uniform" && dist != "hot" {
		return redirectConfig{}, fmt.Errorf("--distribution invalida: %q", *distribution)
	}
	if *hotRatio <= 0 || *hotRatio > 1 {
		return redirectConfig{}, errors.New("--hot-ratio deve estar entre 0 (exclusivo) e 1")
	}
	selectedHot := strings.TrimSpace(*hotCode)
	if selectedHot == "" {
		selectedHot = codes[0]
	}
	if dist == "hot" && !contains(codes, selectedHot) {
		return redirectConfig{}, fmt.Errorf("--hot-code %q nao esta na lista", selectedHot)
	}
	c.baseURL = strings.TrimRight(strings.TrimSpace(c.baseURL), "/")
	return redirectConfig{common: c, codes: codes, distribution: dist, hotRatio: *hotRatio, hotCode: selectedHot}, nil
}

func parseCreateConfig(args []string) (createConfig, error) {
	fs := flag.NewFlagSet("create", flag.ContinueOnError)
	fs.SetOutput(io.Discard)
	var c commonConfig
	parseCommon(fs, &c.baseURL, &c.rate, &c.duration, &c.concurrency, &c.timeout)
	urlTemplate := fs.String("url-template", "https://example.com/item/{n}", "Template da URL. Use {n} para o contador")
	token := fs.String("token", "", "JWT Bearer token (obrigatório)")
	start := fs.Int("start", 1, "Valor inicial de {n}")
	out := fs.String("out", "", "Arquivo para salvar requestIds/resultado (opcional)")
	if err := fs.Parse(args); err != nil {
		return createConfig{}, err
	}
	if err := validateCommon(c); err != nil {
		return createConfig{}, err
	}
	if strings.TrimSpace(*token) == "" {
		return createConfig{}, errors.New("--token é obrigatório (JWT do usuário)")
	}
	if !strings.Contains(*urlTemplate, "{n}") {
		return createConfig{}, errors.New("--url-template deve conter {n}")
	}
	c.baseURL = strings.TrimRight(strings.TrimSpace(c.baseURL), "/")
	return createConfig{common: c, urlTemplate: *urlTemplate, token: strings.TrimSpace(*token), start: *start, out: strings.TrimSpace(*out)}, nil
}

func loadCodes(raw string, file string) ([]string, error) {
	var codes []string
	add := func(v string) {
		v = strings.TrimSpace(v)
		if v == "" {
			return
		}
		codes = append(codes, v)
	}
	for _, part := range strings.Split(raw, ",") {
		add(part)
	}
	if strings.TrimSpace(file) != "" {
		f, err := os.Open(file)
		if err != nil {
			return nil, fmt.Errorf("abrir --codes-file: %w", err)
		}
		defer f.Close()
		scanner := bufio.NewScanner(f)
		for scanner.Scan() {
			line := strings.TrimSpace(scanner.Text())
			if line == "" || strings.HasPrefix(line, "#") {
				continue
			}
			add(line)
		}
		if err := scanner.Err(); err != nil {
			return nil, fmt.Errorf("ler --codes-file: %w", err)
		}
	}
	return dedupe(codes), nil
}

func dedupe(values []string) []string {
	seen := make(map[string]struct{}, len(values))
	out := make([]string, 0, len(values))
	for _, v := range values {
		if _, ok := seen[v]; ok {
			continue
		}
		seen[v] = struct{}{}
		out = append(out, v)
	}
	return out
}

func contains(values []string, needle string) bool {
	for _, v := range values {
		if v == needle {
			return true
		}
	}
	return false
}
func runRedirect(cfg redirectConfig) report {
	picker := newPicker(cfg)
	return runCommon(cfg.common, func(ctx context.Context, client *http.Client, scheduled time.Time, seq int64) result {
		code := picker.pick()
		req, err := http.NewRequestWithContext(ctx, http.MethodGet, cfg.common.baseURL+"/"+code, nil)
		if err != nil {
			return result{status: 0, latency: time.Since(scheduled), err: "request_build"}
		}
		resp, err := client.Do(req)
		latency := time.Since(scheduled)
		if err != nil {
			return result{status: 0, latency: latency, err: classifyErr(err)}
		}
		_, _ = io.Copy(io.Discard, resp.Body)
		_ = resp.Body.Close()
		r := result{status: resp.StatusCode, latency: latency}
		if resp.StatusCode < 300 || resp.StatusCode >= 400 {
			r.err = fmt.Sprintf("http_%d", resp.StatusCode)
		}
		return r
	})
}

func runCreate(cfg createConfig) (report, []string) {
	var (
		mu       sync.Mutex
		created  []string
		seqNum   atomic.Int64
	)
	seqNum.Store(int64(cfg.start - 1))

	rep := runCommon(cfg.common, func(ctx context.Context, client *http.Client, scheduled time.Time, _ int64) result {
		n := seqNum.Add(1)
		longURL := strings.ReplaceAll(cfg.urlTemplate, "{n}", fmt.Sprintf("%d", n))
		payload := map[string]string{"longUrl": longURL}
		body, _ := json.Marshal(payload)
		req, err := http.NewRequestWithContext(ctx, http.MethodPost, cfg.common.baseURL+"/api/links", bytes.NewReader(body))
		if err != nil {
			return result{status: 0, latency: time.Since(scheduled), err: "request_build"}
		}
		req.Header.Set("Content-Type", "application/json")
		req.Header.Set("Authorization", "Bearer "+cfg.token)

		resp, err := client.Do(req)
		latency := time.Since(scheduled)
		if err != nil {
			return result{status: 0, latency: latency, err: classifyErr(err)}
		}
		respBody, _ := io.ReadAll(resp.Body)
		_ = resp.Body.Close()

		r := result{status: resp.StatusCode, latency: latency}
		if resp.StatusCode != http.StatusAccepted {
			r.err = fmt.Sprintf("http_%d", resp.StatusCode)
			return r
		}

		var cr createResult
		if err := json.Unmarshal(respBody, &cr); err == nil && cr.RequestID != "" {
			mu.Lock()
			created = append(created, cr.RequestID)
			mu.Unlock()
			r.created = &cr
		}
		return r
	})

	return rep, created
}

func runCommon(cfg commonConfig, fn func(ctx context.Context, client *http.Client, scheduled time.Time, seq int64) result) report {
	transport := &http.Transport{
		MaxIdleConns:        cfg.concurrency,
		MaxIdleConnsPerHost: cfg.concurrency,
		IdleConnTimeout:     90 * time.Second,
	}
	client := &http.Client{
		Transport: transport,
		Timeout:   cfg.timeout,
		CheckRedirect: func(req *http.Request, via []*http.Request) error {
			return http.ErrUseLastResponse
		},
	}

	interval := time.Duration(float64(time.Second) / cfg.rate)
	ctx, cancel := context.WithTimeout(context.Background(), cfg.duration)
	defer cancel()

	results := make(chan result, cfg.concurrency*2)
	var wg sync.WaitGroup
	sem := make(chan struct{}, cfg.concurrency)
	var sent atomic.Int64
	var seq atomic.Int64

	start := time.Now()
	deadline := start.Add(cfg.duration)

	go func() {
		next := start
		for {
			next = next.Add(interval)
			if next.After(deadline) {
				break
			}
			sleepUntil(ctx, next)
			if ctx.Err() != nil {
				break
			}
			scheduled := next
			n := seq.Add(1)

			select {
			case sem <- struct{}{}:
			case <-ctx.Done():
				closeWhenDone(&wg, results)
				return
			}

			sent.Add(1)
			wg.Add(1)
			go func(scheduled time.Time, n int64) {
				defer wg.Done()
				defer func() { <-sem }()
				results <- fn(ctx, client, scheduled, n)
			}(scheduled, n)
		}

		wg.Wait()
		close(results)
	}()

	statuses := make(map[int]int64)
	errorsByType := make(map[string]int64)
	latencies := make([]time.Duration, 0, int(cfg.rate*cfg.duration.Seconds())+16)
	var successes int64
	var failures int64

	for r := range results {
		latencies = append(latencies, r.latency)
		if r.err != "" {
			failures++
			errorsByType[r.err]++
		} else {
			successes++
		}
		if r.status != 0 {
			statuses[r.status]++
		}
	}

	elapsed := time.Since(start)
	if elapsed <= 0 {
		elapsed = time.Millisecond
	}

	rep := report{
		total:     int64(len(latencies)),
		successes: successes,
		failures:  failures,
		realRPS:   float64(len(latencies)) / elapsed.Seconds(),
		statuses:  statuses,
		errors:    errorsByType,
	}
	rep.p50, rep.p95, rep.p99 = percentiles(latencies)
	if rep.total == 0 {
		rep.total = sent.Load()
	}
	return rep
}

type picker struct {
	cfg redirectConfig
	rng *rand.Rand
}

func newPicker(cfg redirectConfig) picker {
	return picker{cfg: cfg, rng: rand.New(rand.NewSource(time.Now().UnixNano()))}
}

func (p picker) pick() string {
	if p.cfg.distribution == "uniform" || len(p.cfg.codes) == 1 {
		return p.cfg.codes[p.rng.Intn(len(p.cfg.codes))]
	}
	if p.rng.Float64() < p.cfg.hotRatio {
		return p.cfg.hotCode
	}
	for {
		c := p.cfg.codes[p.rng.Intn(len(p.cfg.codes))]
		if c != p.cfg.hotCode {
			return c
		}
		if len(p.cfg.codes) == 1 {
			return c
		}
	}
}

func sleepUntil(ctx context.Context, t time.Time) {
	for {
		d := time.Until(t)
		if d <= 0 {
			return
		}
		if d > 20*time.Millisecond {
			d = 20 * time.Millisecond
		}
		timer := time.NewTimer(d)
		select {
		case <-ctx.Done():
			timer.Stop()
			return
		case <-timer.C:
		}
	}
}

func closeWhenDone(wg *sync.WaitGroup, ch chan result) {
	wg.Wait()
	close(ch)
}

func classifyErr(err error) string {
	if errors.Is(err, context.DeadlineExceeded) {
		return "timeout"
	}
	if errors.Is(err, context.Canceled) {
		return "canceled"
	}
	msg := err.Error()
	switch {
	case strings.Contains(msg, "timeout"):
		return "timeout"
	case strings.Contains(msg, "connection refused"):
		return "connection_refused"
	case strings.Contains(msg, "no such host"):
		return "dns"
	default:
		return "network"
	}
}

func percentiles(values []time.Duration) (p50, p95, p99 time.Duration) {
	if len(values) == 0 {
		return 0, 0, 0
	}
	sorted := append([]time.Duration(nil), values...)
	sort.Slice(sorted, func(i, j int) bool { return sorted[i] < sorted[j] })
	p50 = percentile(sorted, 0.50)
	p95 = percentile(sorted, 0.95)
	p99 = percentile(sorted, 0.99)
	return p50, p95, p99
}

func percentile(sorted []time.Duration, p float64) time.Duration {
	if len(sorted) == 0 {
		return 0
	}
	if p <= 0 {
		return sorted[0]
	}
	if p >= 1 {
		return sorted[len(sorted)-1]
	}
	rank := int(p*float64(len(sorted)) + 0.9999999999)
	if rank < 1 {
		rank = 1
	}
	if rank > len(sorted) {
		rank = len(sorted)
	}
	return sorted[rank-1]
}

func printReport(mode string, cfg commonConfig, rep report, extra string) {
	fmt.Println("== Salto loadtest ==")
	fmt.Printf("modo:         %s\n", mode)
	fmt.Printf("alvo:         %s\n", cfg.baseURL)
	if extra != "" {
		fmt.Printf("detalhe:      %s\n", extra)
	}
	fmt.Printf("taxa alvo:    %.2f req/s\n", cfg.rate)
	fmt.Printf("duracao:      %s\n", cfg.duration)
	fmt.Printf("concorrencia: %d\n", cfg.concurrency)
	fmt.Println()
	fmt.Printf("total:        %d\n", rep.total)
	fmt.Printf("sucessos:     %d\n", rep.successes)
	fmt.Printf("falhas:       %d\n", rep.failures)
	fmt.Printf("rps real:     %.2f\n", rep.realRPS)
	fmt.Printf("p50:          %s\n", rep.p50.Round(time.Microsecond))
	fmt.Printf("p95:          %s\n", rep.p95.Round(time.Microsecond))
	fmt.Printf("p99:          %s\n", rep.p99.Round(time.Microsecond))
	printStatuses(rep.statuses)
	printErrors(rep.errors)
	for _, n := range rep.notes {
		fmt.Printf("nota:         %s\n", n)
	}
}

func printStatuses(statuses map[int]int64) {
	if len(statuses) == 0 {
		fmt.Println("status:       (nenhum)")
		return
	}
	keys := make([]int, 0, len(statuses))
	for k := range statuses {
		keys = append(keys, k)
	}
	sort.Ints(keys)
	parts := make([]string, 0, len(keys))
	for _, k := range keys {
		parts = append(parts, fmt.Sprintf("%d=%d", k, statuses[k]))
	}
	fmt.Printf("status:       %s\n", strings.Join(parts, " "))
}

func printErrors(errs map[string]int64) {
	if len(errs) == 0 {
		fmt.Println("erros:        (nenhum)")
		return
	}
	keys := make([]string, 0, len(errs))
	for k := range errs {
		keys = append(keys, k)
	}
	sort.Strings(keys)
	parts := make([]string, 0, len(keys))
	for _, k := range keys {
		parts = append(parts, fmt.Sprintf("%s=%d", k, errs[k]))
	}
	fmt.Printf("erros:        %s\n", strings.Join(parts, " "))
}

func writeLines(path string, lines []string) error {
	f, err := os.Create(path)
	if err != nil {
		return err
	}
	defer f.Close()
	w := bufio.NewWriter(f)
	for _, line := range lines {
		if _, err := w.WriteString(line + "\n"); err != nil {
			return err
		}
	}
	return w.Flush()
}
