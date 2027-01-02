#include <alsa/asoundlib.h>
#include <errno.h>
#include <stdio.h>
#include <unistd.h>

typedef int LPBCREATE_RESULT;

#define LPBCREATE_OK 0
#define LPBCREATE_FAILEDOPENSEQUENCER 1
#define LPBCREATE_FAILEDSETCLIENTNAME 2
#define LPBCREATE_FAILEDCREATEPORT 3

#define MAX_SEND_ATTEMPTS_COUNT 1000

// Every port is both a destination and a source: data sent to a port
// is sent back to the port's subscribers, so the port works as a loopback device
int main(int argc, char *argv[])
{
    printf("Creating client...\n");

    snd_seq_t* sequencer;

    int result = snd_seq_open(&sequencer, "default", SND_SEQ_OPEN_DUPLEX, 0);
    if (result < 0)
    {
        fprintf(stderr, "Failed to open sequencer: %s\n", snd_strerror(result));
        return LPBCREATE_FAILEDOPENSEQUENCER;
    }

    result = snd_seq_set_client_name(sequencer, "LoopbackClient");
    if (result < 0)
    {
        fprintf(stderr, "Failed to set client name: %s\n", snd_strerror(result));
        return LPBCREATE_FAILEDSETCLIENTNAME;
    }

    snd_seq_set_client_pool_input(sequencer, 1000);
    snd_seq_set_client_pool_output(sequencer, 1000);

    for (int i = 1; i < argc; i++)
    {
        printf("Creating port '%s'...\n", argv[i]);

        int port = snd_seq_create_simple_port(
            sequencer,
            argv[i],
            SND_SEQ_PORT_CAP_READ | SND_SEQ_PORT_CAP_SUBS_READ | SND_SEQ_PORT_CAP_WRITE | SND_SEQ_PORT_CAP_SUBS_WRITE | SND_SEQ_PORT_CAP_DUPLEX,
            SND_SEQ_PORT_TYPE_MIDI_GENERIC | SND_SEQ_PORT_TYPE_APPLICATION);
        if (port < 0)
        {
            fprintf(stderr, "Failed to create port: %s\n", snd_strerror(port));
            return LPBCREATE_FAILEDCREATEPORT;
        }

        printf("OK (%d:%d)\n", snd_seq_client_id(sequencer), port);
    }

    printf("Waiting for data...\n");
    fflush(stdout);

    while (1)
    {
        snd_seq_event_t* event = NULL;

        result = snd_seq_event_input(sequencer, &event);
        if (result == -ENOSPC)
        {
            fprintf(stderr, "Input buffer overrun\n");
            continue;
        }

        if (result < 0 || event == NULL)
            continue;

        if (event->type >= SND_SEQ_EVENT_CLIENT_START && event->type <= SND_SEQ_EVENT_PORT_UNSUBSCRIBED)
            continue;

        snd_seq_event_t outputEvent = *event;
        snd_seq_ev_set_source(&outputEvent, event->dest.port);
        snd_seq_ev_set_subs(&outputEvent);
        snd_seq_ev_set_direct(&outputEvent);

        for (int i = 0; i < MAX_SEND_ATTEMPTS_COUNT; i++)
        {
            result = snd_seq_event_output_direct(sequencer, &outputEvent);
            if (result >= 0 || (result != -EAGAIN && result != -ENOMEM))
                break;

            usleep(1000);
        }

        if (result < 0)
            fprintf(stderr, "Failed to send data back: %s\n", snd_strerror(result));
    }

    return LPBCREATE_OK;
}
